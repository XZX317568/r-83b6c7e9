import unittest
import fetch_workshop as workshop


class WorkshopInventoryTests(unittest.TestCase):
    def test_repeated_preview_links_preserve_browse_order(self):
        self.assertEqual(workshop.ordered_ids('<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=123">'
            '<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=123&x=1">'
            '<a href="filedetails/?id=7">'), ["123", "7"])

    def test_login_or_empty_page_does_not_invent_candidates(self):
        self.assertEqual(workshop.ordered_ids('<a href="/login/home">Sign in</a>'), [])

    def test_details_must_cover_same_game_and_complete_inventory(self):
        valid = {"publishedfileid": "123", "consumer_app_id": workshop.APP_ID, "result": 1}
        payload = lambda items: {"response": {"publishedfiledetails": items}}
        self.assertEqual(workshop.validate_details(["123"], payload([valid]))["123"], valid)
        for items in ([], [{**valid, "consumer_app_id": 1}], [{**valid, "result": 9}]):
            with self.subTest(items=items), self.assertRaises(RuntimeError):
                workshop.validate_details(["123"], payload(items))


if __name__ == "__main__":
    unittest.main()
