# Issue Tracker

Specs and tickets live in GitHub Issues for
ismaeldiaz1213/friend.exe.

Use gh as the primary interface. For multiline issue bodies
and comments, write the text to a temporary file and use
--body-file.

Publish specs and implementation tickets with ready-for-agent.
Read the full issue and comments before working.

Use native GitHub sub-issues for parent-child relationships.
Use native issue dependencies for blocking edges where supported.
Otherwise record parent and blocker references in issue bodies.

Do not close or modify parent issues when publishing child tickets.
Only close issues when their work is complete.

PRs as a request surface is disabled.
