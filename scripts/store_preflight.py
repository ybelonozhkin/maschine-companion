"""Read-only Store readiness audit; failures are not Microsoft certification."""
import argparse
import os
import json
from pathlib import Path
import re
from urllib.parse import urlparse
from build_common import ROOT
from stamp_build import source_hash, version


def audit(submission, product_version, dirty, build=None):
    failures = []
    if int(product_version.split(".")[0]) == 0:
        failures.append("Store package major version must be at least 1; approve the first release version.")
    if dirty:
        failures.append("Source has unpublished/uncommitted changes; a Store candidate requires a clean exact revision.")
    for field in ("privacyPolicyUrl", "supportUrl"):
        if field == "supportUrl" and not submission.get(field):
            continue  # Store support may use the public email instead.
        url = urlparse(submission.get(field, ""))
        if url.scheme != "https" or not url.netloc or url.username or url.password:
            failures.append("Provide a public HTTPS " + field + ".")
    for field in ("privacyControllerName", "privacyContact"):
        if not submission.get(field, "").strip():
            failures.append("Complete " + field + " for the privacy notice.")
    for field in ("privacyReviewed", "releaseVersionApproved", "hardwareReviewNotesApproved", "listingReviewed", "accountTypeReviewed"):
        if submission.get(field) is not True:
            failures.append("Owner review pending: " + field)
    if build:
        if build.get("sourceModified"):
            failures.append("Build was made from modified source; commit then rebuild for Store.")
        if build.get("version") != product_version:
            failures.append("Build version differs from Version.props.")
        if build.get("channel") != "store":
            failures.append("Rebuild using Build-Companion.ps1 -Channel store.")
        if build.get("sourceHash") != source_hash():
            failures.append("Source changed since the build; rebuild before submission.")
    else:
        failures.append("A stamped build record is required.")
    return failures


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path)
    args=parser.parse_args()
    import subprocess
    directory=os.environ.get("DMM_STORE_DIR")
    if not directory:
        parser.error("Set DMM_STORE_DIR to the publisher input directory outside the checkout.")
    inputs=Path(directory).resolve()
    if inputs==ROOT or ROOT in inputs.parents:
        parser.error("Keep publisher inputs outside the checkout.")
    for name in ("Submission.json", "StoreIdentity.json"):
        if not (inputs/name).is_file():
            parser.error("Missing publisher input: " + name)
    submission=json.loads((inputs/"Submission.json").read_text(encoding="utf-8-sig"))
    build_path=ROOT/"artifacts/build-identity.json"
    build=json.loads(build_path.read_text(encoding="utf-8")) if build_path.exists() else None
    dirty=bool(subprocess.check_output(["git","status","--porcelain"],cwd=ROOT).strip())
    failures=audit(submission,version(),dirty,build)
    revision=subprocess.check_output(["git","rev-parse","HEAD"],cwd=ROOT,text=True).strip()
    if build and build.get("revision") != revision:
        failures.append("Compiled build revision differs from the current checkout.")
    privacy=(ROOT/"PRIVACY.md").read_text(encoding="utf-8")
    for field in ("privacyControllerName","privacyContact"):
        if submission.get(field) and submission[field] not in privacy:
            failures.append("Privacy document must include the agreed " + field + ".")
    result=dict(readyForSubmission=not failures,localAuditOnly=True,version=version(),blockers=failures,
                manualChecks=["Public URLs must be reachable without authentication and match actual behavior.",
                              "Final exact MSIX needs clean-Windows install/update/uninstall, controller/Live/lifecycle acceptance and Partner Center certification.",
                              "Policy 10.14 account type must fit the actual commercial activity; an Individual account is not automatic clearance.",
                              "Review runFullTrust, third-party notices, external instrument/Live dependencies and hardware instructions."])
    if args.output:
        args.output.parent.mkdir(parents=True,exist_ok=True)
        args.output.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(result,indent=2))
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
