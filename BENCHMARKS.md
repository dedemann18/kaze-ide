# Gust beta measurements

One Windows development machine, .NET Framework 4.8, optimized x64 process. Run `./work/speed.ps1 gust` from the repository root. Each workload checks that its output stays consistent across 15 timed executions following compilation and a first run. These figures are local measurements, with no cross-language speed claims.

| Workload | Warm median in ms |
| --- | ---: |
| Indexing | 0.078 |
| Numeric list | 0.219 |
| Math | 0.374 |
| Count primes | 2.618 |
| SIMD | 0.232 |
| Statistics | 3.608 |
| Text | 0.372 |

The sum benchmark exercises a compiler reduction and is below useful stopwatch resolution. Run `./work/stress.ps1` for repeated scaling of one million values and a 5,000-statement program. Both passed. Sampled peak working sets were 100.4 MiB and 164.9 MiB respectively. These include the runtime, vary by host and do not establish leak freedom.

