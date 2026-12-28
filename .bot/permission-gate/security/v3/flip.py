import ctypes, os, sys, time
libc = ctypes.CDLL(None, use_errno=True)
a, b = sys.argv[1].encode(), sys.argv[2].encode()
period = float(os.environ.get('PERIOD', '0'))
while True:
    libc.renameat2(-100, a, -100, b, 2)   # RENAME_EXCHANGE
    if period:
        time.sleep(period)
