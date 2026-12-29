# Versioning and diagnostic builds

`Version.props` is the single product-version source. Use MAJOR.MINOR.PATCH: incompatible
public behavior/data changes, compatible features, fixes. Keep Unreleased work
in CHANGELOG until an actual agreed release; build timestamps never invent a
release. Platform releases may ship independently; each shipped package has its
own acceptance record. A wire protocol/settings schema changes independently
from marketing version, with migration and compatibility tests.

Build entry points create one UTC Build ID, full Git revision, source hash,
modified-source flag and channel. MSBuild embeds these in all managed assemblies.
The same identity is used by manager, Settings and shared libraries in one build.
About and logs read compiled metadata, not the mutable working directory.
Direct SDK builds without a stamp are labelled unstamped; normal product builds
use the scripts. A stamp is build provenance, not proof of release/certification.

Windows MSIX uses product version plus a zero fourth component for Store;
local update tests alone may use TestRevision. Each Store update needs a higher
applicable package version. Version 0.x is a pre-release development number and
must be changed to an approved major >=1 before Store packaging. Build IDs stay
separate from numeric package versions. Actual installed package identity is
included in diagnostic details because Store may alter its revision component.
Android display version follows Version.props; its numeric ApplicationVersion
(versionCode) must be increased independently before each Play release. Mac
CFBundleVersion will need its own monotonic packaging counter; no Mac package
is implemented yet.

Use Build-Companion.ps1 [-Channel development|preview|store], Build-UiPreview.ps1
or build_android.py. Each complete build produces artifacts/build-identity.json.
Prepare-Distribution refuses mixed manager/Settings build IDs. Store preflight
also rejects source changes after the build and requires a clean exact revision.
Archive each released package/hash, source commit, build identity, SDK/workloads,
acceptance results and matching symbols privately. Keep PDBs/source paths out of
the consumer package. Build helpers archive the manager/shared and Settings assemblies with their
matching managed PDBs in ignored artifacts/symbols/<build-id>, then exclude PDBs
from the consumer package. Preserve that private folder before final release. The native MIDI bridge
has a separate native build; retain its matching symbols/toolchain too.

Manager logs are local, bounded per session and pruned to recent sessions/30 days.
Settings writes bounded records on failures. Best-effort crash records capture
exceptions/build identity, not memory dumps. The fatal handler does not suppress
a fatal exception to keep the app falsely alive. Native crashes, abrupt power loss
and hard hangs may bypass managed handlers; local records are not guaranteed.

A user-selected support text report masks known serials, personal paths and
email-shaped strings; includes bounded log excerpts; excludes music/settings
files. Masking is assistance, not guaranteed anonymity: the user reviews before
sharing. No upload service or analytics SDK is introduced. A future uploader
requires explicit opt-in, a real destination, withdrawal controls, retention,
processor/transfer review and an updated public policy before implementation.
Partner Center Health/WER is an independent Microsoft path, affected by user
Windows diagnostic settings and symbol availability; it is not a guaranteed
complete crash inbox.

## Controller-test evidence

`tests/fixtures/mikro-native-20261017.txt` replays a captured pad/velocity and
transport session. It does not contain every physical button combination.
`mikro-command-contract.csv` is an independent expected **synthetic** input
contract, not a newly recorded USB session. ControllerContractTests replays 32
button/Shift command mappings plus modifier/Grid/strip lifecycles through the
production decoder. Existing tests cover all 16 pads, velocity/pressure, encoder,
USB short-packet normalization, reconnection and music/ownership cleanup.

Maschine power is handled in the Windows host and shared power policy; its hold
and cancellation tests are separate. Sampling, Perform, Auto and Lock
have no current shared command; their physical presence is not a feature promise.
Chords adds a synthetic bit-29 command contract; a fresh physical button capture
and musical acceptance on Windows/Android remain separate checks.
Physical LED brightness/delay, audio feel, USB power and actual OS sleep/wake
still require device acceptance. A user assumption about sleep is not a pass.
