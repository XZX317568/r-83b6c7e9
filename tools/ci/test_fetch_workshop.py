import json
import unittest
import fetch_workshop as workshop


class WorkshopInventoryTests(unittest.TestCase):
    def test_only_the_exact_browse_query_defines_rank(self):
        items = [{"publishedfileid": "123", "star_rating": 5, "total_votes": 7}]
        query = {"queryKey": ["workshop_browse", {"appid": workshop.APP_ID, "browse_sort": "toprated", "page": 1}],
                 "state": {"data": {"eresult": 1, "results": items}}}
        page = {"renderContext": {"queryData": json.dumps({"queries": [query]})}}
        html = '<a href="filedetails/?id=999">recommendation</a><script id="valve-ssr-data">' + json.dumps(page) + '</script>'
        self.assertEqual(workshop.browse_items(html, "toprated"), items)
        with self.assertRaises(RuntimeError):
            workshop.browse_items(html, "trend")

    def test_login_or_empty_page_does_not_invent_candidates(self):
        with self.assertRaises(RuntimeError):
            workshop.browse_items('<a href="/login/home">Sign in</a>', "trend")

    def test_details_must_cover_same_game_and_complete_inventory(self):
        valid = {"publishedfileid": "123", "consumer_app_id": workshop.APP_ID, "result": 1}
        payload = lambda items: {"response": {"publishedfiledetails": items}}
        self.assertEqual(workshop.validate_details(["123"], payload([valid]))["123"], valid)
        for items in ([], [{**valid, "consumer_app_id": 1}], [{**valid, "result": 9}]):
            with self.subTest(items=items), self.assertRaises(RuntimeError):
                workshop.validate_details(["123"], payload(items))


if __name__ == "__main__":
    unittest.main()
