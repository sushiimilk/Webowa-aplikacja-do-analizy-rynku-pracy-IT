import json
import os
import time
from collections import deque
from collections.abc import Callable
from pathlib import Path


class RateLimiter:
    """Twardy limit zapytań: najwyżej `max_requests` w każdym oknie `window_seconds`
    i co najmniej `min_interval` sekund między kolejnymi zapytaniami.

    Wołaj `wait()` przed każdym zapytaniem – metoda sama czeka tyle, ile trzeba.

    Z `state_file` czasy zapytań są zapisywane w pliku i czytane z niego przed każdym
    zapytaniem, więc limit obowiązuje też między uruchomieniami scrapera (i gdy działają
    dwa naraz). Wtedy `clock` musi być zegarem ściennym (`time.time`), nie `time.monotonic`.
    """

    def __init__(
        self,
        max_requests: int,
        window_seconds: float,
        min_interval: float,
        clock: Callable[[], float] = time.time,
        sleep: Callable[[float], None] = time.sleep,
        state_file: Path | None = None,
    ) -> None:
        self.max_requests = max_requests
        self.window_seconds = window_seconds
        self.min_interval = min_interval
        self._clock = clock
        self._sleep = sleep
        self._state_file = state_file
        self._sent: deque[float] = deque()  # czasy wysłanych zapytań, od najstarszego

    def wait(self) -> None:
        if self._state_file is not None:
            self._sent = self._load()

        now = self._clock()

        # 1. Odstęp od poprzedniego zapytania.
        if self._sent:
            gap = self._sent[-1] + self.min_interval - now
            if gap > 0:
                self._sleep(gap)
                now = self._clock()

        # 2. Okno: dopóki w ostatnich `window_seconds` jest już `max_requests` zapytań,
        #    czekamy, aż najstarsze z nich wypadnie z okna.
        while True:
            while self._sent and self._sent[0] <= now - self.window_seconds:
                self._sent.popleft()
            if len(self._sent) < self.max_requests:
                break
            self._sleep(self._sent[0] + self.window_seconds - now)
            now = self._clock()

        self._sent.append(now)

        if self._state_file is not None:
            self._save()

    def _load(self) -> deque[float]:
        # Brak pliku = jeszcze nic nie wysłaliśmy. Uszkodzony plik kończy się wyjątkiem –
        # nie zgadujemy, ile zapytań poszło.
        if not self._state_file.exists():
            return deque()
        return deque(sorted(json.loads(self._state_file.read_text(encoding="utf-8"))))

    def _save(self) -> None:
        # Najpierw plik tymczasowy, potem podmiana – przerwany zapis nie zostawi
        # uszkodzonego pliku.
        self._state_file.parent.mkdir(parents=True, exist_ok=True)
        tmp = self._state_file.with_suffix(".tmp")
        tmp.write_text(json.dumps(list(self._sent)), encoding="utf-8")
        os.replace(tmp, self._state_file)
