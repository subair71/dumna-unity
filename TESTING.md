# Dumna 0.6.0 | Android test build

Use Unity 6000.0.85f2, Android ARM64, minimum API 24. Open Shola and use Dumna > Prepare forest before building locally. Cloud Build uses DumnaCloud.PreExport and runs RaceChecks before packaging. Keep Native/DumnaAds.java in the project root under Native. The Android postprocessor includes it and requests the Google Mobile Ads sample app and SDK. Network access to Google Maven is necessary at build time.

## Jungle build

The starting jungle is Shola Falls. Reach the next zone at 200 m to unlock its start for free, or use banked coins. Bamboo Hollow, Moss Caverns and Firefly Grove cost 60, 110 and 180 coins respectively. Check the transitions through a full 800 m run. Test the fallen tree crossing and both water lanes. Old paw balances use the same wallet key. Den has missions and the skin store. Spin records a single award before animation so force-closing cannot repeat it. Rescue is available once per run via either 25 coins or a completed opt-in test ad. Close or skip an ad to check that no life is granted.

## Service activation

The internal build works offline. Firebase configuration is supplied by DUMNA_FIREBASE_JSON or Native/google-services.json matching com.bilvok.dumna.shola. Use the Android client file only. Never upload service-account keys. Enable anonymous sign-in and Firestore, deploy Server/firestore.rules in a dedicated project, then use Camp > Events > Leaderboard and refresh on two separate devices. The first refresh creates a public pseudonymous score. Both players must submit 100 m before redemption. A claim credits 50 coins per account when refreshed. Local credit totals are idempotent within a save. Reinstalls, account switching and modified game clients need stronger server-side validation before public competitions. Analytics defaults off, opt in under Camp > Store. Test run_start, run_end, map_discovered, map_unlock, daily_reward, daily_spin, invite_reward, skin_equipped, rewarded_life and rewarded_coins. Camp > Sync still uses the separate optional backup service.

Billing uses two non-consumable Play products, dumna_remove_ads and dumna_starter. Configure the Play license verification public key in DUMNA_PLAY_PUBLIC_KEY and publish to an internal test track using the upload key. With no public key the demo store grants local test benefits only. Keep test progress separate from paying accounts. Before release add server-side entitlement validation, refund reconciliation and protection against replay across devices. Verify pending payments, cancellation, acknowledgement and restoration with licensed testers. Ads are test-only.

## Test checklist on a phone

- Update from 0.5. Start Adventure and finish 800 m, then finish the timed run. Try the 100–140 m water section from both side lanes and the bridge in the centre. Inspect replay after a collision. Replay reconstructs recent runner poses and nearby obstacles, without replaying rewards or every pickup.
- Camp includes UTC daily rewards, a Monday week reset, level chests, badges and a local demo store. Purchases have no billing. Check voluntary Google test ads on returning to Home after cooldown. Check buzz, steady camera, all four quality levels and FPS targets including automatic downshift.
- Sync is optional. Server/camp.py is a local test backend. Run python -B Server/check.py, then python Server/camp.py on the host. For remote testing configure HTTPS with request limits, timeouts and rate limiting on a reverse proxy to localhost port 8620. Use only a trusted host. Keep the private key secret. Save uploads progress and an anonymous best score. Loading requires explicit replacement. Keys in this testing build use local preferences. Add platform secure storage, account recovery, authenticated anti-cheat, abuse protection and deletion controls before public deployment. The diagnostic action shares a count of managed errors only.
- For an owner-signed bundle, switch to Android and run Dumna > Build signed Android bundle with DUMNA_STORE, DUMNA_ALIAS, DUMNA_STORE_PASS and DUMNA_KEY_PASS in a private signing environment. Never commit credentials. The bundle still has demo store and ad logic. Test using an internal track before release.

- Install over 0.3 and check the wallet and Classic record. Cycle the home pace button, checking separate best distances. Look for ground slip in Sprint and at speed transitions. To bake motion from the project root use python SourceArt/gallop.py for Classic and add --sprint for the fast track.
- Check Den > Today before and after a run. Goals should pay once on settlement and reset at UTC midnight. Buy an upgrade and switch between unlocked coats. Restart to check persistence. Verify the wallet never goes negative.
- Collect ten consecutive gold tokens and compare the five-paw bonus with a missed token. Check magnet pull across lanes. With at least 25 saved paws, continue after a collision, verify three protected seconds and no second continue.
- Check both FPS targets, disabled hints, branches, rocks, log clearance and the guide at small and wide aspect ratios.

- Start each environment from the home arrows. The distance counter starts at zero. Cross the boundary at 200 m and look for clipping or gaps. Run a full 800 m circuit. Inspect eyes, legs, tree edges, vines, shadows and light changes.
- Try a short swipe, a long drag, reversing mid-turn, a jump into a dive and a second jump just before landing. Verify pause, resume, incoming calls and backgrounding. Compare both sensitivity choices and steady camera.
- Collect a shield and a multiplier. Check a shield absorbs one hit. Restart the app after completing a run and confirm the record and wallet persist. Check a skipped demo gives nothing and a completed bonus doubles that run only once.
- Offline demos are the default. Settings > Google test ads connects the Google SDK for this session. Check the home banner, interstitial after every third finish with a 90 second cooldown, and optional rewarded placement. No full screen placement should appear mid-run. Check online, flight mode, ad cancellation, lost connectivity and return to the app. Use test IDs only. The offline card acts as a fallback for unavailable fullscreen inventory.
- Test on low and high memory phones. Measure frame time, thermal throttling and memory over a 30 minute run, and inspect an Android crash log if startup fails.

## Release work

Keep demo builds in internal testing. Before publishing, verify upgrade signing with the owner's upload key and build a release AAB. Replace sample ads only after audience, consent, privacy disclosures, ad settings and store review are complete. Review licenses in NOTICE.txt. Device QA and playtesting are separate from build-time simulations.
