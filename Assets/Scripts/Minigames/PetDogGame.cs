using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Pet Biscuit: a rhythm game locked to the theme music (120 BPM).
    /// Paw notes slide toward the target; hit Space / arrows / click on the beat.
    /// Every 4 hits earns a token; misses earn nothing.
    /// </summary>
    public class PetDogGame : MinigameScene
    {
        protected override string GameId => "dog";
        protected override string Title => "Pet Biscuit";
        protected override string IconName => "icon_dog";
        protected override string Instructions => "Pet Biscuit to the beat!\nPress SPACE (or click) when a paw reaches the circle.";
        protected override string IntroLine => "biscuit LOVES pets";

        const float Bpm = 120f;
        const float SecPerBeat = 60f / Bpm;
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

        [Header("Pet Biscuit")]
        [SerializeField] Image dog;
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

        protected override void LayoutGame(RectTransform page)
        {
            dog = UI.Img(page, Art.Get("dog_idle"), null, "Biscuit");
            dog.RT().Place(470, 70, 460, 394);

            // PlayPal's hand (the big pointer), flipped to point down at Biscuit's head
            hand = UI.Img(page, Art.Get("hand"), null, "PlayPalHand");
            var hrt = hand.RT();
            hrt.Place(0, 0, 130, 156);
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

        protected override IEnumerator Play()
        {
            maxScore = Chart.Length;
            var hrt = hand.RT();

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
            double startDsp = AudioManager.I.ScheduleMusicFromStart("music_theme", 0.25);
            float endBeat = Chart[Chart.Length - 1] + LeadBeats + 3f;
            Say("ready... go!", "happy");
            int lastWagBeat = -1;
            bool saidMid = false;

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

                // Biscuit wags on the beat once you're doing well
                int wholeBeat = Mathf.FloorToInt(beat);
                if (wholeBeat != lastWagBeat)
                {
                    lastWagBeat = wholeBeat;
                    if (Time.time > petUntil)
                        dog.sprite = Art.Get(streak >= 3 && wholeBeat % 2 == 0 ? "dog_wag" : "dog_idle");
                }

                var to = Time.time < petUntil ? handDown : handUp;
                hrt.anchoredPosition = Vector2.Lerp(hrt.anchoredPosition, to, Time.deltaTime * 18f);

                if (!saidMid && hits >= 10) { saidMid = true; Say("hes wagging!!", "happy"); }
                yield return null;
            }

            SetPauseable(true);
            dog.sprite = Art.Get("dog_idle");
            score = hits;
            bool good = hits >= Chart.Length * 0.6f;
            Say(good ? "good boy biscuit" : "u gotta go with the music", good ? "happy" : "neutral");
            yield return new WaitForSeconds(2.0f);
        }

        void Hit(bool perfect)
        {
            hits++;
            streak++;
            petUntil = Time.time + 0.18f;
            dog.sprite = Art.Get("dog_pet");
            AudioManager.Play("pet", 0.8f, perfect ? 1.05f : 0.95f);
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
