# Dumna 0.2.0 | Android test build

Use Unity 6000.0.85f2, Android ARM64, minimum API 24. Open Shola and use Dumna > Prepare forest before building locally. Cloud Build uses DumnaCloud.PreExport and runs RaceChecks before packaging. Keep Native/DumnaAds.java in the project root under Native. The Android postprocessor includes it and requests the Google Mobile Ads sample app and SDK. Network access to Google Maven is necessary at build time.

## Test checklist on a phone

- Start each environment from the home arrows. The distance counter starts at zero. Cross the boundary at 200 m and look for clipping or gaps. Run a full 800 m circuit. Inspect eyes, legs, tree edges, rooflines, shadows and light changes.
- Try a short swipe, a long drag, reversing mid-turn, a jump into a dive and a second jump just before landing. Verify pause, resume, incoming calls and backgrounding. Compare both sensitivity choices and steady camera.
- Collect a shield and a multiplier. Check a shield absorbs one hit. Restart the app after completing a run and confirm the record and wallet persist. Check a skipped demo gives nothing and a completed bonus doubles that run only once.
- Offline demos are the default. Settings > Google test ads connects the Google SDK for this session. Check the home banner, interstitial after every third finish with a 90 second cooldown, and optional rewarded placement. No full screen placement should appear mid-run. Check online, flight mode, ad cancellation, lost connectivity and return to the app. Use test IDs only. The offline card acts as a fallback for unavailable fullscreen inventory.
- Test on low and high memory phones. Measure frame time, thermal throttling and memory over a 30 minute run, and inspect an Android crash log if startup fails.

## Release work

Keep demo builds in internal testing. Before publishing, verify upgrade signing with the owner's upload key and build a release AAB. Replace sample ads only after audience, consent, privacy disclosures, ad settings and store review are complete. Review licenses in NOTICE.txt. Device QA and playtesting are separate from build-time simulations.
