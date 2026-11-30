# OVERSTACK

Private development repository. Candidate: 4.66 QA. Combat baseline: 4.65.

The large self-contained HTML sources are stored losslessly in `source-parts/` with a manifest. Run `python assemble.py` to generate both HTML files and verify SHA-256. Do not edit the generated files without updating the source manifest and parts.

Visual QA will run in Firefox and WebKit. Technical checks do not certify AAA art quality; screenshots must be reviewed and all applicable benchmark criteria scored independently. Preserve the approved combat HUD and original location backgrounds. Do not reduce polish or testing because of deadlines. Target minimum 8/10 per criterion; untested criteria are N/A.
