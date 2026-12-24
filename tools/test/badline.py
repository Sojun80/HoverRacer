"""A bad network line for testing: python3 -I badline.py LISTEN_PORT HOST_PORT DELAY_MS JITTER_MS LOSS_PERCENT
Join at 127.0.0.1:LISTEN_PORT instead of the host's own port. Delay is one way."""
import heapq, random, select, socket, sys, time
listen, host, delay, jitter, loss = int(sys.argv[1]), int(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
front = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); front.bind(("127.0.0.1", listen))
backs, waiting, n = {}, [], 0
while True:
    wait = max(0.0, waiting[0][0] - time.time()) if waiting else 0.2
    for s in select.select([front, *backs.values()], [], [], wait)[0]:
        try: data, who = s.recvfrom(65535)
        except OSError: continue
        if s is front:
            if who not in backs: backs[who] = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); backs[who].bind(("127.0.0.1", 0))
            out, to = backs[who], ("127.0.0.1", host)
        else: out, to = front, next(w for w, b in backs.items() if b is s)
        if random.random() * 100 < loss: continue
        n += 1; heapq.heappush(waiting, (time.time() + max(0, random.gauss(delay, jitter)) / 1000, n, out, to, data))
    while waiting and waiting[0][0] <= time.time():
        _, _, out, to, data = heapq.heappop(waiting)
        try: out.sendto(data, to)
        except OSError: pass
