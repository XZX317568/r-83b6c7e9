import unittest
from reuse_export import validate_comparison


class ExportProvenanceTests(unittest.TestCase):
    def test_packaging_only_changes_allowed_but_unity_changes_fail(self):
        compare = {"base_commit": {"sha": "source"}, "merge_base_commit": {"sha": "source"},
                   "status": "ahead", "total_commits": 3, "files": [{"filename": "tools/ci/build-xcode.sh"}]}
        validate_comparison("source", compare)
        for file in ({"filename": "Assets/a.cs"}, {"filename": "docs/moved", "previous_filename": "Packages/manifest.json"}):
            with self.subTest(file=file), self.assertRaises(RuntimeError):
                validate_comparison("source", {**compare, "files": [file]})
        for change in ({"status": "diverged"}, {"total_commits": 251}, {"files": [{}] * 300}, {"merge_base_commit": {"sha": "other"}}):
            with self.subTest(change=change), self.assertRaises(RuntimeError):
                validate_comparison("source", {**compare, **change})


if __name__ == "__main__":
    unittest.main()
