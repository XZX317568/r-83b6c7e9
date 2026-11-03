"""Read-only official Workshop inventory; no login, downloads or mod execution."""
import datetime
import json
from pathlib import Path
import re
import sys
import urllib.parse
import urllib.request

APP_ID = 4348910
USER_AGENT = "ProbablyStolenPersonalPort/1.0 (public workshop inventory)"


def ordered_ids(html):
    # Steam repeats links for each preview/title. Keep the official page order.
    return list(dict.fromkeys(re.findall(r"(?:sharedfiles/)?filedetails/\?id=([0-9]+)", html)))


def request(url, data=None):
    req = urllib.request.Request(url, data=data, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=45) as response:
        return response.read().decode("utf-8-sig")


def validate_details(ids, payload):
    response = payload.get("response", {})
    details = response.get("publishedfiledetails", [])
    by_id = {str(item["publishedfileid"]): item for item in details}
    if set(ids) != set(by_id):
        raise RuntimeError("Steam details do not cover the requested item IDs")
    for item in details:
        if item.get("result") != 1 or int(item.get("consumer_app_id", 0)) != APP_ID:
            raise RuntimeError("Unavailable or wrong-game Workshop item: " + str(item.get("publishedfileid")))
    return by_id


def collect(output):
    if output.exists():
        raise RuntimeError("Use a fresh evidence directory; do not overwrite a previous inventory")
    output.mkdir(parents=True)
    report = {"appId": APP_ID, "retrievedAt": datetime.datetime.now(datetime.timezone.utc).isoformat(),
              "source": "Official Steam Workshop browse order and public file details",
              "contentDownloaded": False, "lists": []}
    try:
        for label, sort in (("popular-90-days", "trend"), ("toprated-all-time", "toprated")):
            query = urllib.parse.urlencode({"appid": APP_ID, "browsesort": sort,
                "actualsort": sort, "section": "readytouseitems", "days": 90 if sort == "trend" else -1,
                "p": 1, "numperpage": 30, "l": "english"})
            url = "https://steamcommunity.com/workshop/browse/?" + query
            html = request(url)
            (output / (label + ".html")).write_text(html, encoding="utf-8")
            ids = ordered_ids(html)
            if not ids:
                raise RuntimeError("No item IDs found in official " + label + " page; inspect saved HTML")
            report["lists"].append({"label": label, "url": url, "publishedFileIds": ids})
        ids = list(dict.fromkeys(id_ for listing in report["lists"] for id_ in listing["publishedFileIds"]))
        body = {"itemcount": len(ids), **{"publishedfileids[%d]" % i: id_ for i, id_ in enumerate(ids)}}
        payload = json.loads(request("https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/",
                                     urllib.parse.urlencode(body).encode()))
        (output / "file-details.json").write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        by_id = validate_details(ids, payload)
        report["items"] = [{"id": id_, "title": by_id[id_].get("title"),
                            "url": "https://steamcommunity.com/sharedfiles/filedetails/?id=" + id_}
                           for id_ in ids]
        report["result"] = "collected; content and iOS compatibility not assessed"
    except Exception as error:
        report["result"] = "failed"
        report["error"] = str(error)
        raise
    finally:
        (output / "inventory.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"appId": APP_ID, "itemCount": len(ids), "contentDownloaded": False}))


if __name__ == "__main__":
    collect(Path(sys.argv[1]))
