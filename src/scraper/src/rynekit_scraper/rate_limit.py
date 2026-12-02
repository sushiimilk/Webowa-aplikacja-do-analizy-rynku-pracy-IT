import time
from collections import deque
from collections.abc import Callable


class RateLimiter:
    """Twardy limit zapytań: najwyżej `max_requests` w każdym oknie `window_seconds`
    i co najmniej `min_interval` sekund między kolejnymi zapytaniami.

    Wołaj `wait()` przed każdym zapytaniem – metoda sama czeka tyle, ile trzeba.
    """

    def __init__(
        self,
        max_requests: int,
        window_seconds: float,
        min_interval: float,
        clock: Callable[[], float] = time.time,
        sleep: Callable[[float], None] = time.sleep,
    ) -> None:
        self.max_requests = max_requests
        self.window_seconds = window_seconds
        self.min_interval = min_interval
        self._clock = clock
        self._sleep = sleep
        self._sent: deque[float] = deque()  # czasy wysłanych zapytań, od najstarszego

    def wait(self) -> None:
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
