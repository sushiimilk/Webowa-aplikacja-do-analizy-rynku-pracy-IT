import json
import logging
from collections.abc import Iterable

import requests

from rynekit_scraper.models import RawOffer
from rynekit_scraper.rate_limit import RateLimiter
from rynekit_scraper.sources.base import OfferSource

logger = logging.getLogger(__name__)

API_URL = "https://nofluffjobs.com/api/search/posting"
OFFER_URL = "https://nofluffjobs.com/pl/job/"

IT_CATEGORIES = [
    "backend", "fullstack", "frontend", "mobile", "embedded", "testing", "devops",
    "businessintelligence", "ux", "support", "projectmanager", "businessanalyst",
    "security", "productmanagement", "gamedev", "artificialintelligence",
    "sysadministrator", "agile", "data", "erp", "architecture", "other",
]
RAW_SEARCH = "category=" + ",".join(IT_CATEGORIES)

PARAMS = {
    "withSalaryMatch": "true",
    "pageSize": 20,
    "salaryCurrency": "original",
    "salaryPeriod": "original",
    "region": "pl",
    "language": "pl-PL",
}


class NoFluffJobsSource(OfferSource):
    name = "nofluffjobs"

    def __init__(self, user_agent: str, limiter: RateLimiter) -> None:
        self._user_agent = user_agent
        self._limiter = limiter

    def fetch(self) -> Iterable[RawOffer]:
        self.complete = False
        seen = set()
        page_to = 1
        while True:
            self._limiter.wait()
            response = requests.post(
                API_URL,
                params={**PARAMS, "pageTo": page_to},
                json={"rawSearch": RAW_SEARCH},
                headers={
                    "User-Agent": self._user_agent,
                    "Content-Type": "application/infiniteSearch+json",
                    "Accept": "application/json, text/plain, */*"
                },
                timeout=30,
            )
            response.raise_for_status()
            page = response.json()
            logger.info("NoFluffJobs: strona %d z %d", page_to, page["totalPages"])
            new_on_page = 0
            for item in page["postings"]:
                reference = item.get("reference")
                if not reference or not item.get("url") or reference in seen:
                    continue
                seen.add(reference)
                new_on_page += 1
                yield RawOffer(
                    source=self.name,
                    source_offer_id=reference,
                    source_url=OFFER_URL + item["url"],
                    raw_json=json.dumps(item, ensure_ascii=False),
                )
            # najpierw sprawdzamy ostatnia strone: gdy listing sie przesunie, ostatnia strona
            # moze miec same duplikaty, a pobranie i tak jest pelne
            if page_to >= page["totalPages"]:
                # pusta lista to raczej awaria po stronie NFJ niz brak ofert - taki przebieg
                # oznaczony jako pelny pozwolilby ETL usunac wszystkie oferty NFJ
                self.complete = bool(seen)
                if not seen:
                    logger.warning("NoFluffJobs: pusta lista ofert - pobranie niepełne")
                break
            if new_on_page == 0:
                logger.warning(
                    "NoFluffJobs: strona %d nie zawiera nowych ofert - przerywam", page_to
                )
                break
            page_to += 1
