# Windows MSIX development

The Windows package is a full-trust x64 desktop MSIX. The default build creates an unsigned local test package.

## GitHub installer

Use a clean Windows checkout, the toolchain in CONTRIBUTING.md and Inno Setup 7 (tested with 7.1.1). Set DMM_ISCC to the full path of ISCC.exe or add its folder to PATH. Run .\scripts\Build.ps1 -Installer from PowerShell. The compiler packages the verified Windows payload in a versioned setup folder under dist. Distribute only the reviewed installer. The intermediate development ZIP omits the acceptance step.

Setup shows the Windows App SDK terms before installation. Distributors must review the applicable redistribution requirements, including section 3 of [the Microsoft terms](../../LICENSES/windows-app-sdk-terms.txt), and require agreement from their own distributors and end users. Preserve third-party notices. Use your own artwork for modified distributions.

The installer is unsigned by default. For publication, sign the final EXE with an appropriate publisher certificate and timestamp, verify the signature, then regenerate the published SHA-256. Test install, update and removal on a supported Windows machine. The Store build uses a separate command and identity.

## Build

Use the normal pinned Windows SDK/toolchain:

```powershell
.\scripts\Build.ps1 -Package -Msix
```

The ZIP remains available for portable development. MSIX consumes the verified
ZIP staging inventory and omits the portable INI, launcher CMD, source/developer
documents and audit material. Default settings are a read-only example; installed
settings/logs/profiles live in `ApplicationData.Current.LocalFolder`.

For a signed **local-test** package, first create a development signing certificate
under your own procedures, then pass its CurrentUser/My thumbprint explicitly:

```powershell
.\scripts\Build-Msix.ps1 -PackageDirectory <staged-directory> -CertificateThumbprint <thumbprint>
.\scripts\Build-Msix.ps1 -PackageDirectory <staged-directory> -CertificateThumbprint <thumbprint> -TestRevision 1
```

The fixed development identity and test publisher are deliberately distinct from
the eventual Store identity. TestRevision changes only the fourth MSIX component
for local update tests, not the product version or changelog. Store versions must
have a zero fourth component. For publisher builds only, set `DMM_STORE_DIR` to an external directory containing the publisher’s `Submission.json` and `StoreIdentity.json`. Local builds use the development identity.

A Store build requires `-Store` with the exact
Partner Center `-IdentityName`, `-Publisher`, `-PublisherDisplayName`, clean source
and no test revision. It creates an unsigned candidate for Store signing.

No build script trusts certificates or installs a package automatically. Keep
keys and local certificate records outside Git and product payloads. Never ask
ordinary Store users to trust a development certificate or disable protections.

## Runtime and startup

The package targets Windows 11 25H2 and later and declares the Microsoft desktop
VC runtime framework dependency. For local tests, obtain the signed x64 framework
from [Microsoft](https://aka.ms/Microsoft.VCLibs.x64.14.00.Desktop.appx); Store
deployment resolves declared framework dependencies. Windows MIDI Services with
loopback support remains an OS prerequisite and needs runtime verification.
The application does not install a driver, NI service or MIDI service.

The WinUI 3 settings executable is published self-contained, including .NET and
Windows App SDK runtime files. `Build-Settings.ps1` writes a SHA-256 inventory;
distribution/MSIX checks validate every runtime file. The shell and resources.pri
live at the package root, while the tray manager remains in bin. Test the actual
installed shell as well as the unpackaged developer output: opening Settings,
native help, closing/reopening the window and manager shutdown are separate
acceptance checks. SDK redistribution notices are included; confirm the release
EULA satisfies the applicable SDK distribution terms before public distribution.

On an interactive developer desktop, run the actual staged UI against an isolated
settings fixture with `bin/DeluxeMikroManager.Windows.Tests.exe --ui-package
<staged-directory> <new-evidence-folder>`. It uses only the packaged runtime and
guides, checks settings IPC and renders native controls/help; it does not alter
personal settings or prove MSIX registration. This catches publish-only omissions
that a successful launch from the development build folder would miss.

Packaged Start with Windows uses the public StartupTask API, initially disabled.
Windows user/policy disabling is respected. It never writes the portable HKCU Run
entry. `--background` starts without a window; an ordinary launch opens the main
window, including a repeat launch while the tray app is already running.

Settings import is explicitly user-selected. It validates configuration/device
values, stages incoming files and retains a previous-settings backup before
replacement. The app closes afterward so the old live engine cannot overwrite
imported preferences. Import does not move MIDI or modify the source installation.

The Live installer remains an explicit user action with Live closed. It uses the
shipped own PowerShell script under the signed-in user's account; it does not
request elevation or silently scan and write every Live installation.

## Test in a disposable clean Windows VM

`tests/Test-CleanWindows.ps1` validates a transferred ZIP by an explicit expected
SHA-256 and runs the prebuilt net48 regression/MIDI/UI checks without Python,
the .NET SDK, NI software or physical hardware in the guest. Supply the development
test executable/config and existing input fixture separately; they are not product
payload. This portable test remains separate from installed MSIX acceptance.

Do not use the following lifecycle test against an installed personal copy.
It only accepts `AcceleratorDeluxe.DeluxeMikroManager.Dev` with the local-test
publisher and refuses an existing installation or attached Mikro/NI services:

```powershell
.\tests\Test-Msix.ps1 -PackagePath <test.msix> -UpdatePackagePath <revision1.msix> `
  -CertificatePath <public-test.cer> -DependencyPath <Microsoft-VCLibs-x64.appx> `
  -EvidenceDirectory <new-local-folder>
```

Trust the public test certificate in **LocalMachine/TrustedPeople inside the VM**
before installation; Windows requires administrator consent for this test-only
setup. CurrentUser trust alone does not satisfy the normal package trust check.
The test does not import a machine certificate itself. Restore the VM snapshot
or remove the exact temporary certificate after capturing evidence.

The suite checks installed identity, writable data, initial startup state,
embedded self-tests, actual MIDI port creation/open/cleanup, script installation
from read-only package assets, settings/startup preservation across update,
downgrade rejection and uninstall. It verifies retention of MIDI and external
Live scripts and that the portable Run value is untouched. Synthetic MIDI and
library fixtures are evidence, not physical musical tests.

`--package-diagnostics`, `--midi-probe`, `--startup-enable` and `--startup-disable`
are opt-in CLI checks used by this test. They do not turn on startup automatically.
`--midi-probe` requires other Manager instances to be closed.

Before Store submission complete physical controller/Live/lifecycle acceptance.
The Windows App Certification Kit is a supplementary local check of the installed
candidate; final certification is performed in Partner Center. Record
the exact package hash and distinguish static validation, VM runtime and hardware
results. WACK passing alone is not Microsoft certification.

With the official Windows SDK WACK component installed, use an administrator
console in the VM's active user session:

```powershell
.\tests\Test-WindowsCertification.ps1 -PackageFullName <installed-full-name> -EvidenceDirectory <new-folder>
```

This wrapper requires an actual XML PASS report and successful process exit;
having WACK installed or merely launching it is not a passed test.

Store identity, public privacy-policy URL, release EULA, support contact, seller
details, agreed version/pricing and review access to hardware/software still need
owner decisions. No template value is a substitute for those details.

## Submission preflight

Run `python scripts/store_preflight.py --output artifacts/store-preflight.json`.
It reports unresolved version, privacy/contact/URL, listing, review instructions,
account and exact-source build decisions. It never uploads or changes Partner Center.
`packaging/windows/StoreIdentity.json` records the reserved identity; `Submission.json`
contains owner-supplied public metadata and review flags. Store MSIX creation refuses
unresolved items. Passing this local check does not establish legal or Store approval.
