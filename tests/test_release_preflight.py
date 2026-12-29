import sys
from pathlib import Path
import unittest
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"scripts"))
import store_preflight

class StorePreflightTests(unittest.TestCase):
    def test_publisher_directory_is_required_and_external(self):
        for value in ("", str(store_preflight.ROOT), str(store_preflight.ROOT/"packaging")):
            with self.subTest(value=value), patch.dict("os.environ", {"DMM_STORE_DIR": value}), patch.object(sys, "argv", ["preflight"]), patch("sys.stderr"), self.assertRaises(SystemExit) as failure:
                store_preflight.main()
            self.assertEqual(2, failure.exception.code)

    def good(self):
        return dict(privacyPolicyUrl="https://example.com/privacy",supportUrl="https://example.com/support",
                    privacyControllerName="Example person",privacyContact="support@example.com",privacyReviewed=True,
                    releaseVersionApproved=True,hardwareReviewNotesApproved=True,listingReviewed=True,accountTypeReviewed=True)
    def test_unreviewed_metadata_and_pre_release_version_block_submission(self):
        result=store_preflight.audit({},"0.6.0",True,None)
        self.assertTrue(any("major version" in r for r in result))
        self.assertTrue(any("privacyContact" in r for r in result))
        self.assertTrue(any("clean" in r for r in result))
    def test_reviewed_metadata_still_requires_exact_store_build(self):
        with patch.object(store_preflight,"source_hash",return_value="source"):
            build=dict(version="1.0.0",sourceHash="source",channel="store")
            self.assertEqual([],store_preflight.audit(self.good(),"1.0.0",False,build))
            build.update(sourceHash="stale",channel="development")
            self.assertEqual(2,len(store_preflight.audit(self.good(),"1.0.0",False,build)))
    def test_committing_after_a_dirty_build_still_requires_rebuild(self):
        with patch.object(store_preflight,"source_hash",return_value="source"):
            result=store_preflight.audit(self.good(),"1.0.0",False,dict(version="1.0.0",sourceHash="source",channel="store",sourceModified=True))
        self.assertTrue(any("modified source" in r for r in result))
    def test_url_is_public_https_shape_without_credentials(self):
        info=self.good();info['privacyPolicyUrl']='https://user:secret@example.com/privacy'
        with patch.object(store_preflight,"source_hash",return_value="source"):
            result=store_preflight.audit(info,"1.0.0",False,dict(version="1.0.0",sourceHash="source",channel="store"))
        self.assertTrue(any("privacyPolicyUrl" in r for r in result))

if __name__=='__main__':unittest.main()
