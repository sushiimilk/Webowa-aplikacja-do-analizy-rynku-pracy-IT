import logging
import os
from collections.abc import Callable
from pathlib import Path
from typing import Protocol

from dotenv import find_dotenv, load_dotenv

from rynekit_scraper.db import RawOfferWriter, ScrapeRunLog, connect
from rynekit_scraper.models import RawOffer
from rynekit_scraper.rate_limit import RateLimiter
from rynekit_scraper.sources import OfferSource
from rynekit_scraper.sources.nofluffjobs import NoFluffJobsSource
from rynekit_scraper.sources.remoteok import RemoteOkSource
from rynekit_scraper.sources.solidjobs import SolidJobsSource

logger = logging.getLogger(__name__)

DEFAULT_USER_AGENT = "ProjektInzynierski-UKEN-RynekIT/1.0 (s168676@student.uken.krakow.pl)"
SOLIDJOBS_CAMPAIGN = "projektinzynierski-uken-rynekit"
NOFLUFFJOBS_MAX_REQUESTS = 90
NOFLUFFJOBS_WINDOW_SECONDS = 300
NOFLUFFJOBS_MIN_INTERVAL = 3.5
NOFLUFFJOBS_STATE_FILE = Path.home() / ".rynekit-scraper" / "nofluffjobs-requests.json"


class RunLog(Protocol):
    def start(self, source: str) -> int: ...
    def finish(self, run_id: int, offer_count: int, completed: bool) -> None: ...


def run(
    sources: list[OfferSource],
    save: Callable[[RawOffer], None],
    run_log: RunLog | None = None,
) -> int:
    count = 0
    for source in sources:
        run_id = run_log.start(source.name) if run_log else None
        fetched = 0
        completed = False
        try:
            for offer in source.fetch():
                save(offer)
                fetched += 1
            completed = source.complete
        except Exception:
            logger.exception("Źródło %s nie zadziałało", source.name)
        if not completed:
            logger.warning(
                "Źródło %s: pobranie niepełne, ETL nie usunie na jego podstawie ofert", source.name
            )
        if run_log:
            run_log.finish(run_id, fetched, completed)
        count += fetched
    return count


def main() -> None:
    logging.basicConfig(level=logging.INFO)
    load_dotenv(find_dotenv(usecwd=True))

    user_agent = os.environ.get("SCRAPER_USER_AGENT", DEFAULT_USER_AGENT)

    nofluffjobs_limiter = RateLimiter(
        max_requests=NOFLUFFJOBS_MAX_REQUESTS,
        window_seconds=NOFLUFFJOBS_WINDOW_SECONDS,
        min_interval=NOFLUFFJOBS_MIN_INTERVAL,
        state_file=NOFLUFFJOBS_STATE_FILE,
    )

    sources = [
        RemoteOkSource(user_agent),
        SolidJobsSource(user_agent, campaign=SOLIDJOBS_CAMPAIGN),
        NoFluffJobsSource(DEFAULT_USER_AGENT, limiter=nofluffjobs_limiter),
    ]

    with connect() as connection:
        writer = RawOfferWriter(connection)
        total = run(sources, save=writer.save, run_log=ScrapeRunLog(connection))
        connection.commit()

    print(f"Pobrano ofert: {total} (nowe: {writer.inserted}, zaktualizowane: {writer.updated})")


if __name__ == "__main__":
    main()