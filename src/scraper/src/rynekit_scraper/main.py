import logging
import os
from collections.abc import Callable
from pathlib import Path

from dotenv import find_dotenv, load_dotenv

from rynekit_scraper.db import RawOfferWriter, connect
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


def run(sources: list[OfferSource], save: Callable[[RawOffer], None]) -> int:
    count = 0
    for source in sources:
        try:
            for offer in source.fetch():
                save(offer)
                count += 1
        except Exception:
            logger.exception("Źródło %s nie zadziałało", source.name)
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
        total = run(sources, save=writer.save)
        connection.commit()

    print(f"Pobrano ofert: {total} (nowe: {writer.inserted}, zaktualizowane: {writer.updated})")


if __name__ == "__main__":
    main()
