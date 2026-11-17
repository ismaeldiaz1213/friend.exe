using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Pet Biskit: a rhythm game locked to the day's music (<see cref="GameState.MusicBpm"/>).
    /// Paw notes slide toward the target; hit Space / arrows / click on the beat.
    /// Every 4 hits earns a token; misses earn nothing.
    ///   Days 1-2: Biskit loves it and wags.
    ///   Day 3:    the petting hurts. He flinches and whimpers.
    ///   Day 4:    you pet him too hard. He gets really hurt (bandage, harder sounds).
    ///   Day 5:    he's already hurt. Past <see cref="DeathHits"/> hits he stops moving,
    ///             and the notes (and tokens) keep coming. Missing on purpose spares him.
    /// </summary>
    public class PetDogGame : MinigameScene
    {
        protected override string GameId => "dog";
        protected override string Title => "Pet Biskit";
        protected override string IconName => "icon_dog";
        protected override string Instructions => "Pet Biskit to the beat!\nPress SPACE (or click) when a paw reaches the circle.";
        protected override string IntroLine => Day == 1 ? "biskit LOVES pets" : Day == 2 ? "biskit!! hes so happy today" :
                                               Day == 3 ? "be gentle hes kinda grumpy today" : Day == 4 ? "softer ok. hes still hurt from yesterday" : "please dont";

        /// <summary>Seconds per beat of today's music (120 BPM on Days 1 and 3, 122 on Day 2). Beat 1 is at t = 0.</summary>
        static float SecPerBeat => 60f / GameState.MusicBpm;
        /// <summary>Level 3: how many pets Biskit can take.</summary>
        const int DeathHits = 16;
        const float LeadBeats = 8f;          // two bars of music before the first note
        const float PxPerBeat = 210f;
        const float TargetX = 70f;           // inside the lane
        const float Perfect = 0.075f, Good = 0.15f;

        // Note chart in beats (after the lead-in). Gets busier as it goes.
        static readonly float[] Chart =
        {
            0, 2, 4, 6,
            8, 9, 10, 11, 12, 13, 14, 15,
            16, 17, 18, 18.5f, 19, 20, 21, 22, 22.5f, 23,
            24, 26, 27, 28, 30, 31, 32, 33, 34, 35, 36,
        };

        [Header("Pet Biskit")]
        [Tooltip("Biskit in the pixel-art direction (Assets/ArtDirection/Characters/biskit), 6x")]
        [SerializeField] PixelPortrait dog;
        [SerializeField] Image hand;
        [SerializeField] RectTransform lane;
        [SerializeField] Text judge, combo;
        [SerializeField] Vector2 handUp = new Vector2(600, -36), handDown = new Vector2(600, -86);

        class Note
        {
            public float Beat;
            public RectTransform Rt;
            public bool Done;
        }

        int hits, streak;
        float petUntil;
        bool dead;
        string idleSprite = "dog_idle", petSprite = "dog_pet", shownDog;
        Vector2 dogBase;
        bool dogBaseSet;

        protected override void LayoutGame(RectTransform page)
        {
            var dogSlot = UI.Img(page, null, null, "Biskit");
            dogSlot.RT().Place(470, 70, 460, 394);
            dog = PixelPortrait.Build(dogSlot, PixelStage.Asset<CharacterDesign>("Characters/biskit.asset"), 6, 5, "dog_idle", false);

            // PlayPal's hand (the big pointer), flipped to point down at Biskit's head
            hand = UI.Img(page, Art.Get("hand"), null, "PlayPalHand");
            var hrt = hand.RT();
            hrt.Place(0, 0, 96, 120);   // Art/Pixel/hand (16x20) at 6x
            handUp = new Vector2(600, -64);   // the pixel hand has no padding: keep its cuff inside the page
            handDown = new Vector2(600, -114);
            hrt.anchoredPosition = handUp;
            hrt.localRotation = Quaternion.Euler(0, 0, 180);

            var laneBox = UI.Bevel(page, UI.Sunken, "Lane");
            laneBox.RT().Place(20, 462, 1016, 70);
            lane = UI.Node(laneBox.transform, "Notes (spawned)");
            lane.Fill(4, 4, 4, 4);
            lane.gameObject.AddComponent<RectMask2D>();
            UI.Img(lane, UI.Dot, new Color(0.95f, 0.75f, 0.2f, 0.5f), "Target").RT().Place(TargetX - 31, 0, 62, 62);

            judge = UI.Label(page, "", 30, UI.Ink, TextAnchor.MiddleCenter, Fonts.Kid, FontStyle.Bold, "Judgement");
            judge.RT().Place(20, 400, 220, 50);
            combo = UI.Label(page, "", 20, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Combo");
            combo.RT().Place(30, 20, 400, 60);
        }

        /// <summary>
        /// The old sprite names -> Biskit's rig (same calls, same timing as before): faces, the bandage from Day 4,
        /// and "dog_dead" = his still face, tipped over on his side.
        /// </summary>
        void ShowDog(string sprite)
        {
            if (dog == null || sprite == shownDog) return;   // called every frame by the beat loop
            shownDog = sprite;
            string expr = "happy";
            bool bandage = false, down = false;
            switch (sprite)
            {
                case "dog_wag": case "dog_pet": expr = "joy"; break;
                case "dog_sad": expr = "sad"; break;
                case "dog_flinch": expr = "flinch"; break;
                case "dog_hurt": expr = "sad"; bandage = true; break;
                case "dog_hurt_flinch": expr = "flinch"; bandage = true; break;
                case "dog_dead": expr = "still"; bandage = true; down = true; break;
            }
            var rt = (RectTransform)dog.character.transform;
            if (!dogBaseSet) { dogBase = rt.anchoredPosition; dogBaseSet = true; }
            rt.localRotation = Quaternion.Euler(0, 0, down ? 90 : 0);
            rt.anchoredPosition = dogBase + (down ? new Vector2(0, -48) : Vector2.zero);   // on his side, on the floor
            dog.SetFace(new FaceParams
            {
                expression = expr,
                blink = down ? BlinkMode.Never : BlinkMode.Natural,
                extrasAdd = bandage ? new[] { "bandage" } : new string[0],
            });
        }

        protected override IEnumerator Play()
        {
            maxScore = Chart.Length;
            var hrt = hand.RT();
            if (Day == 3) { idleSprite = "dog_sad"; petSprite = "dog_flinch"; }
            else if (Day >= 4) { idleSprite = "dog_hurt"; petSprite = "dog_hurt_flinch"; }
            ShowDog(idleSprite);

            var notes = new List<Note>();
            foreach (var b in Chart)
            {
                var img = UI.Img(lane, Art.Get("icon_dog"), null, "Paw");
                var rt = img.RT();
                rt.Place(-200, 4, 54, 54);
                notes.Add(new Note { Beat = b + LeadBeats, Rt = rt });
            }

            // Lock music to a known start so beats line up with the audio clock.
            SetPauseable(false);
            double startDsp = AudioManager.I.ScheduleMusicFromStart(GameState.DayMusic, 0.25);
            float endBeat = Chart[Chart.Length - 1] + LeadBeats + 3f;
            Say(Level == 1 ? "ready... go!" : Level == 2 ? "gently ok" : "playpal no", Level == 1 ? "happy" : Mood);
            int lastWagBeat = -1;
            bool saidMid = false, saidLate = false;

            while (true)
            {
                float beat = (float)(AudioSettings.dspTime - startDsp) / SecPerBeat;
                if (beat > endBeat) break;

                foreach (var n in notes)
                {
                    if (n.Done) continue;
                    n.Rt.SetCenter(TargetX + (n.Beat - beat) * PxPerBeat, 31);
                    if ((beat - n.Beat) * SecPerBeat > Good)
                    {
                        n.Done = true;
                        n.Rt.gameObject.SetActive(false);
                        Miss();
                    }
                }

                if (Inp.Beat)
                {
                    Note best = null;
                    float bestDt = 999;
                    foreach (var n in notes)
                    {
                        if (n.Done) continue;
                        float dt = Mathf.Abs((n.Beat - beat) * SecPerBeat);
                        if (dt < bestDt) { bestDt = dt; best = n; }
                    }
                    if (best != null && bestDt <= Good)
                    {
                        best.Done = true;
                        best.Rt.gameObject.SetActive(false);
                        Hit(bestDt <= Perfect);
                    }
                }

                // Biskit wags on the beat once you're doing well (Level 1 only)
                int wholeBeat = Mathf.FloorToInt(beat);
                if (wholeBeat != lastWagBeat)
                {
                    lastWagBeat = wholeBeat;
                    if (Time.time > petUntil && !dead)
                        ShowDog(Level == 1 && streak >= 3 && wholeBeat % 2 == 0 ? "dog_wag" : idleSprite);
                }

                var to = Time.time < petUntil ? handDown : handUp;
                hrt.anchoredPosition = Vector2.Lerp(hrt.anchoredPosition, to, Time.deltaTime * 18f);

                if (Level == 1 && !saidMid && hits >= 10) { saidMid = true; Say("hes wagging!!", "happy"); }
                if (Day == 3)
                {
                    if (!saidMid && hits >= 8) { saidMid = true; Say("i think hes scared", "unsure"); }
                    if (!saidLate && hits >= 16) { saidLate = true; Say("ur petting him too hard", "sad"); }
                }
                if (Day == 4)
                {
                    if (!saidMid && hits >= 6) { saidMid = true; Say("thats too hard", "sad"); }
                    if (!saidLate && hits >= 14) { saidLate = true; Say("PLAYPAL ur hurting him", "scared"); }
                }
                if (Level >= 3 && !dead)
                {
                    if (!saidMid && hits >= 6) { saidMid = true; Say("stop!! ur hurting him", "cry"); }
                    if (!saidLate && hits >= 12) { saidLate = true; Say("PLAYPAL STOP", "cry"); }
                }
                yield return null;
            }

            SetPauseable(true);
            score = hits;
            bool good = hits >= Chart.Length * 0.6f;
            if (Level == 1)
            {
                ShowDog("dog_idle");
                Say(good ? "good boy biskit" : "u gotta go with the music", good ? "happy" : "neutral");
            }
            else if (Level == 2)
            {
                ShowDog(idleSprite);
                if (good || Day == 4) GameState.SetFlag("biskit_hurt");
                if (Day == 4) Say(hits > 10 ? "hes limping" : "its ok biskit", "sad");
                else Say(good ? "ok thats enough" : "its ok biskit", "sad");
            }
            else if (dead)
            {
                GameState.SetFlag("biskit_dead");
                Say("biskit get up", "cry");
            }
            else
            {
                GameState.SetFlag("biskit_spared");
                ShowDog(idleSprite);
                Say("u stopped", "sad");
            }
            yield return new WaitForSeconds(Level >= 3 ? 3.0f : 2.0f);
        }

        void Hit(bool perfect)
        {
            hits++;
            streak++;
            petUntil = Time.time + 0.18f;
            if (dead)
            {
                // nothing happens anymore, except the tokens
                AudioManager.Play("pet", 0.5f, 0.7f);
                StartCoroutine(UI.Shake(dog.RT(), 4f, 0.15f));
            }
            else
            {
                ShowDog(petSprite);
                if (Day >= 4) AudioManager.Play("pet_hard", 0.9f, Random.Range(0.85f, 1.0f));   // too hard
                else AudioManager.Play("pet", 0.8f, perfect ? 1.05f : 0.95f);
                if (Day == 4 && hits % 2 == 0) AudioManager.Play("snd_dog_sad", 0.45f, 1.35f);
                if (Day == 3 && hits % 3 == 0) AudioManager.Play("snd_dog_sad", 0.35f, 1.25f);
                if (Level >= 3 && hits % 2 == 1) AudioManager.Play("snd_dog_sad", 0.55f, 1.45f);
                if (Level >= 3 && hits >= DeathHits)
                {
                    dead = true;
                    ShowDog("dog_dead");
                    AudioManager.Play("snd_dog_sad", 0.6f, 0.7f);
                    Say("biskit?", "scared");
                }
            }
            judge.text = perfect ? "Perfect!" : "Good";
            judge.color = perfect ? new Color32(30, 140, 50, 255) : new Color32(40, 90, 170, 255);
            StartCoroutine(UI.Pop(judge.transform, 0.15f));
            combo.text = streak >= 3 ? "Combo x" + streak : "";
            if (hits % 4 == 0) Award(1);
        }

        void Miss()
        {
            streak = 0;
            judge.text = "Miss";
            judge.color = new Color32(170, 40, 40, 255);
            combo.text = "";
            AudioManager.Play("miss", 0.5f);
        }
    }
}
