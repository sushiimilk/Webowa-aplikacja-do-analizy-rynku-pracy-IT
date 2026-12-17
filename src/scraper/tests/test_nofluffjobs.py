import json
from pathlib import Path

import pytest
import requests

from rynekit_scraper.sources import nofluffjobs
from rynekit_scraper.sources.nofluffjobs import NoFluffJobsSource

PAGES = json.loads((Path(__file__).parent / "data" / "nofluffjobs.json").read_text("utf-8"))


class FakeResponse:
    def __init__(self, page: dict | None, status_code: int = 200) -> None:
        self.page = page
        self.status_code = status_code

    def raise_for_status(self) -> None:
        if self.status_code != 200:
            raise requests.HTTPError(f"{self.status_code} Error")

    def json(self) -> dict:
        return self.page


class FakeLimiter:
    """Zamiast czekać, zapisuje w `events`, że ktoś zapytał limiter."""

    def __init__(self, events: list[str]) -> None:
        self.events = events

    def wait(self) -> None:
        self.events.append("wait")


@pytest.fixture
def events() -> list[str]:
    return []


@pytest.fixture
def calls(monkeypatch: pytest.MonkeyPatch, events: list[str]) -> list[dict]:
    """Podmienia requests.post: zwraca stronę wg pageTo i zapisuje, o co pytano."""
    calls = []

    def fake_post(url: str, params: dict, json: dict, headers: dict, **kwargs) -> FakeResponse:
        calls.append({"url": url, "params": params, "json": json, "headers": headers})
        events.append("request")
        return FakeResponse(PAGES[params["pageTo"] - 1])

    monkeypatch.setattr(nofluffjobs.requests, "post", fake_post)
    return calls


def make_source(events: list[str]) -> NoFluffJobsSource:
    return NoFluffJobsSource(user_agent="test-agent", limiter=FakeLimiter(events))


@pytest.fixture
def offers(calls: list[dict], events: list[str]) -> list:
    return list(make_source(events).fetch())


def test_one_offer_per_reference_from_all_pages_without_missing_url(offers: list) -> None:
    # AAAA0001 jest na stronie 2 razy (dwa miasta), BBBB0002 nie ma `url`
    assert [offer.source_offer_id for offer in offers] == ["AAAA0001", "CCCC0003"]


def test_stops_after_last_page(offers: list, calls: list[dict]) -> None:
    assert [call["params"]["pageTo"] for call in calls] == [1, 2]


def test_marks_fetch_complete_after_last_page(calls: list[dict], events: list[str]) -> None:
    source = make_source(events)
    list(source.fetch())
    assert source.complete is True


def test_asks_limiter_before_every_request(offers: list, events: list[str]) -> None:
    assert events == ["wait", "request", "wait", "request"]


def test_sends_it_categories_and_our_user_agent(offers: list, calls: list[dict]) -> None:
    for call in calls:
        assert call["json"]["rawSearch"].startswith("category=backend,")
        assert call["headers"]["User-Agent"] == "test-agent"
        assert call["headers"]["Content-Type"] == "application/infiniteSearch+json"


def test_offer_has_source_and_link(offers: list) -> None:
    offer = offers[0]
    assert offer.source == "nofluffjobs"
    assert offer.source_url == "https://nofluffjobs.com/pl/job/java-developer-acme-warszawa"


def test_raw_json_keeps_first_row_unchanged(offers: list) -> None:
    assert json.loads(offers[1].raw_json) == PAGES[1]["postings"][0]


def test_stops_on_first_error_without_retry(
    monkeypatch: pytest.MonkeyPatch, events: list[str]
) -> None:
    sent = []

    def blocked_post(url: str, **kwargs) -> FakeResponse:
        sent.append(url)
        return FakeResponse(None, status_code=429)

    monkeypatch.setattr(nofluffjobs.requests, "post", blocked_post)

    source = make_source(events)
    with pytest.raises(requests.HTTPError):
        list(source.fetch())
    assert len(sent) == 1
    assert source.complete is False


def test_stops_when_page_brings_no_new_offers(
    monkeypatch: pytest.MonkeyPatch, events: list[str]
) -> None:
    same_page = {**PAGES[0], "totalPages": 5}
    sent = []

    def repeating_post(url: str, params: dict, **kwargs) -> FakeResponse:
        sent.append(params["pageTo"])
        return FakeResponse(same_page)

    monkeypatch.setattr(nofluffjobs.requests, "post", repeating_post)

    source = make_source(events)
    offers = list(source.fetch())
    assert sent == [1, 2]
    assert [offer.source_offer_id for offer in offers] == ["AAAA0001"]
    assert source.complete is False


def test_last_page_with_only_duplicates_is_still_complete(
    monkeypatch: pytest.MonkeyPatch, events: list[str]
) -> None:
    # listing przesunal sie w trakcie crawla: ostatnia strona ma tylko oferty, ktore juz byly
    same_page = {**PAGES[0], "totalPages": 2}
    sent = []

    def repeating_post(url: str, params: dict, **kwargs) -> FakeResponse:
        sent.append(params["pageTo"])
        return FakeResponse(same_page)

    monkeypatch.setattr(nofluffjobs.requests, "post", repeating_post)

    source = make_source(events)
    list(source.fetch())
    assert sent == [1, 2]
    assert source.complete is True


def test_empty_listing_is_not_complete(
    monkeypatch: pytest.MonkeyPatch, events: list[str]
) -> None:
    # pusta lista oznaczona jako pelna pozwolilaby ETL usunac wszystkie oferty NFJ
    empty_page = {**PAGES[0], "postings": [], "totalPages": 0}
    monkeypatch.setattr(
        nofluffjobs.requests, "post", lambda url, **kwargs: FakeResponse(empty_page)
    )

    source = make_source(events)
    assert list(source.fetch()) == []
    assert source.complete is False
