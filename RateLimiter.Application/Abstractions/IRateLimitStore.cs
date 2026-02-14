using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RateLimiter.Application.Abstractions
{
   
        public interface IRateLimitStore
        {
            Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
            Task SetAsync(string key, string value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
            Task<long> IncrementAsync(string key, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
            Task<bool> KeyExistsAsync(string key, CancellationToken cancellationToken = default);
        }
    
}
