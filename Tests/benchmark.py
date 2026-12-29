"""Linux harness. Run after dotnet build Tests -c Release."""
import resource,subprocess,time
t=time.monotonic()
subprocess.run(['dotnet','Tests/bin/Release/net10.0/TransferRelay.Tests.dll'],check=True)
elapsed=time.monotonic()-t
stats=resource.getrusage(resource.RUSAGE_CHILDREN)
print(f'{elapsed:.2f}s wall, {stats.ru_maxrss/1024:.1f} MiB peak RSS, {100*(stats.ru_utime+stats.ru_stime)/elapsed:.1f}% CPU (one core = 100%)')
