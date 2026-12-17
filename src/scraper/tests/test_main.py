from collections.abc import Iterable

from rynekit_scraper import main
from rynekit_scraper.main import run
from rynekit_scraper.models import RawOffer
from rynekit_scraper.sources import OfferSource


class FakeSource(OfferSource):
    name = "fake"

    def fetch(self) -> Iterable[RawOffer]:
        self.complete = False
        yield RawOffer("fake", "1", "https://example.com/1", "{}")
        yield RawOffer("fake", "2", "https://example.com/2", "{}")
        self.complete = True


class BrokenSource(OfferSource):
    name = "broken"

    def fetch(self) -> Iterable[RawOffer]:
        raise RuntimeError("Source not responding")


class IncompleteSource(FakeSource):
    name = "incomplete"

    def fetch(self) -> Iterable[RawOffer]:
        yield from super().fetch()
        self.complete = False


class FakeRunLog:
    def __init__(self, events: list[str] | None = None) -> None:
        self.finished: list[tuple[str, int, bool]] = []
        self._names: dict[int, str] = {}
        self._events = events if events is not None else []

    def start(self, source: str) -> int:
        run_id = len(self._names) + 1
        self._names[run_id] = source
        return run_id

    def finish(self, run_id: int, offer_count: int, completed: bool) -> None:
        self._events.append("finish")
        self.finished.append((self._names[run_id], offer_count, completed))


class BrokenStartRunLog(FakeRunLog):
    """Jak brak tabeli stg.ScrapeRuns: zapis startu przebiegu sie wywala."""

    def start(self, source: str) -> int:
        raise RuntimeError("Invalid object name 'stg.ScrapeRuns'")


class BrokenFinishRunLog(FakeRunLog):
    def finish(self, run_id: int, offer_count: int, completed: bool) -> None:
        raise RuntimeError("Invalid object name 'stg.ScrapeRuns'")


def test_run_counts_offers_from_all_sources() -> None:
    assert run([FakeSource(), FakeSource()], save=lambda offer: None) == 4


def test_run_passes_every_offer_to_save() -> None:
    saved: list[RawOffer] = []
    run([FakeSource()], save=saved.append)
    assert [offer.source_offer_id for offer in saved] == ["1", "2"]


def test_run_without_sources_returns_zero() -> None:
    assert run([], save=lambda offer: None) == 0


def test_failing_source_does_not_stop_run() -> None:
    assert run([BrokenSource(), FakeSource()], save=lambda offer: None) == 2


def test_run_log_marks_full_fetch_as_completed() -> None:
    log = FakeRunLog()
    run([FakeSource()], save=lambda offer: None, run_log=log)
    assert log.finished == [("fake", 2, True)]


def test_run_log_marks_failed_source_as_not_completed() -> None:
    log = FakeRunLog()
    run([BrokenSource(), FakeSource()], save=lambda offer: None, run_log=log)
    assert log.finished == [("broken", 0, False), ("fake", 2, True)]


def test_run_log_marks_source_stopped_early_as_not_completed() -> None:
    log = FakeRunLog()
    run([IncompleteSource()], save=lambda offer: None, run_log=log)
    assert log.finished == [("incomplete", 2, False)]


def test_broken_run_log_start_does_not_lose_offers() -> None:
    saved: list[RawOffer] = []
    commits: list[str] = []
    total = run(
        [FakeSource(), FakeSource()],
        save=saved.append,
        run_log=BrokenStartRunLog(),
        commit=lambda: commits.append("commit"),
    )
    assert total == 4
    assert len(saved) == 4
    assert commits == ["commit", "commit"]


def test_broken_run_log_finish_does_not_stop_next_source() -> None:
    saved: list[RawOffer] = []
    total = run([FakeSource(), FakeSource()], save=saved.append, run_log=BrokenFinishRunLog())
    assert total == 4
    assert len(saved) == 4


def test_offers_are_committed_before_run_is_marked_finished() -> None:
    events: list[str] = []
    run(
        [FakeSource(), FakeSource()],
        save=lambda offer: None,
        run_log=FakeRunLog(events),
        commit=lambda: events.append("commit"),
    )
    assert events == ["commit", "finish", "commit", "finish"]


def test_failed_source_still_commits_what_it_fetched() -> None:
    commits: list[str] = []
    run([BrokenSource()], save=lambda offer: None, commit=lambda: commits.append("commit"))
    assert commits == ["commit"]


def test_long_fetch_is_committed_in_batches(monkeypatch) -> None:
    monkeypatch.setattr(main, "COMMIT_EVERY", 2)

    class FiveOffers(OfferSource):
        name = "five"

        def fetch(self) -> Iterable[RawOffer]:
            for i in range(5):
                yield RawOffer("five", str(i), f"https://example.com/{i}", "{}")
            self.complete = True

    commits: list[str] = []
    run([FiveOffers()], save=lambda offer: None, commit=lambda: commits.append("commit"))
    # po 2. i 4. ofercie oraz na koncu zrodla
    assert len(commits) == 3
