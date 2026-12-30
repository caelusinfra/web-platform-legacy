using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Persistence;
using Aisaka.Services;
using ServiceProvider = Aisaka.Services.ServiceProvider;

namespace Aisaka.Web.Controllers.GamePersistence
{
    [ApiController]
    [Route("/persistence")]
    [Host("gamepersistence.caelus.lol")]
    public class PersistenceController : ControllerBase
    {
        private static readonly Regex QkeyPattern = new(@"^qkeys\[(\d+)\]\.(scope|key|target)$", RegexOptions.Compiled);

        [HttpPost("increment")]
        public async Task<dynamic> IncrementPersistence(long placeId, string key, string type, string scope, string target, int value)
        {
            if (!isServer)
                return BadRequest();

            return new
            {
                data = (object?)null,
            };
        }

        [HttpPost("getSortedValues")]
        public async Task<dynamic> GetSortedPersistenceValues(long placeId, string type, string scope, string key, int pageSize, bool ascending, int inclusiveMinValue = 0, int inclusiveMaxValue = 0)
        {
            if (!isServer)
                return BadRequest();

            try
            {
                using var ds = ServiceProvider.GetOrCreate<DataStoreService>();
                var entries = await ds.GetSortedValues(placeId, type, scope, key, pageSize, ascending, inclusiveMinValue, inclusiveMaxValue);

                return new
                {
                    data = new
                    {
                        Entries = entries,
                        ExclusiveStartKey = (string?)null,
                    },
                };
            }
            catch (Exception)
            {
                return new
                {
                    data = new
                    {
                        Entries = new List<object>(),
                        ExclusiveStartKey = (string?)null,
                    },
                };
            }
        }

        [HttpPost("getv2")]
        public async Task<dynamic> GetPersistenceV2(long placeId, string type, string scope)
        {
            if (!isServer)
                return BadRequest();

            try
            {
                Request.EnableBuffering();
                var rawBody = await new StreamReader(Request.Body).ReadToEndAsync();
                Request.Body.Position = 0;

                if (rawBody.StartsWith("&"))
                {
                    rawBody = rawBody.Substring(1);
                }

                using var ds = ServiceProvider.GetOrCreate<DataStoreService>();
                var result = new List<GetKeyEntry>();

                if (string.IsNullOrWhiteSpace(rawBody))
                {
                    // Empty body - maybe form data?
                    if (Request.HasFormContentType)
                    {
                        var form = await Request.ReadFormAsync();
                        // New: parse qkeys[n].scope, qkeys[n].key, qkeys[n].target pattern
                        var staged = new Dictionary<int, Dictionary<string, string>>();
                        foreach (var k in form.Keys)
                        {
                            var m = QkeyPattern.Match(k);
                            if (!m.Success) continue;
                            int idx = int.Parse(m.Groups[1].Value);
                            var field = m.Groups[2].Value; // scope|key|target
                            if (!staged.ContainsKey(idx)) staged[idx] = new Dictionary<string, string>();
                            staged[idx][field] = form[k];
                        }
                        foreach (var entry in staged.OrderBy(e => e.Key))
                        {
                            var dataMap = entry.Value;
                            if (!dataMap.ContainsKey("key"))
                            {
                                continue;
                            }
                            var kScope = dataMap.ContainsKey("scope") ? dataMap["scope"] : scope;
                            var kTarget = dataMap.ContainsKey("target") ? dataMap["target"] : "";
                            var kKey = dataMap["key"];
                            var res = await ds.Get(placeId, type, kScope, kKey, kTarget);
                            if (!string.IsNullOrWhiteSpace(res))
                            {
                                result.Add(new GetKeyEntry
                                {
                                    Key = kKey,
                                    Scope = kScope,
                                    Target = kTarget,
                                    Value = res,
                                });
                            }
                        }
                    }
                }
                else
                {
                    // Process NDJSON lines
                    var requests = rawBody.Split("\n").Where(c => !string.IsNullOrWhiteSpace(c)).Distinct();

                    foreach (var request in requests)
                    {
                        try
                        {
                            var des = System.Text.Json.JsonSerializer.Deserialize<GetKeyScope>(request);
                          
                            var res = await ds.Get(placeId, type, des.scope ?? scope, des.key, des.target);
                            if (!string.IsNullOrWhiteSpace(res))
                            {
                                result.Add(new GetKeyEntry()
                                {
                                    Key = des.key,
                                    Scope = des.scope ?? scope,
                                    Target = des.target,
                                    Value = res,
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.GamePersistence, $"[warn] persistence/getv2: failed to parse request line: {ex.Message}");
                        }
                    }
                }

                return new
                {
                    data = result,
                };
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.GamePersistence, $"[error] persistence/getv2 failed: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [HttpPost("set")]
        public async Task<dynamic> Set(long placeId, string key, string type, string scope, string target, int valueLength)
        {
            // { "data" : value }
            if (!isServer)
                return BadRequest();

            try
            {
                // Read body - must be done before any model binding
                Request.EnableBuffering(); // Allow multiple reads
                var rawBody = await new StreamReader(Request.Body).ReadToEndAsync();
                Request.Body.Position = 0; // Reset for potential re-reads

                string data;

                if (string.IsNullOrEmpty(rawBody))
                {
                    // Body is empty after read - try form data
                    Request.Body.Position = 0; // Reset stream

                    if (Request.HasFormContentType)
                    {
                        var form = await Request.ReadFormAsync();

                        if (form.ContainsKey("data"))
                        {
                            data = form["data"];
                           
                        }
                        else if (form.Keys.Count > 0)
                        {
                            // Maybe the data is the first form value, or the key itselff
                            data = form[form.Keys.First()];
                        }
                        else
                        {
                            return BadRequest("No data provided");
                        }
                    }
                    else if (Request.Query.ContainsKey("data"))
                    {
                        data = Request.Query["data"];
                    }
                    else
                    {
                        return BadRequest("No data provided");
                    }
                }
                else
                {
                    try
                    {
                        // Try to parse as JSON: {"data":"value"}
                        var request = System.Text.Json.JsonSerializer.Deserialize<SetRequest>(rawBody);
                        data = request.data;
                    }
                    catch (Exception)
                    {
                        // Use raw body as data
                        data = rawBody;
                    }
                }

                // DataStoreService.Set signature: (placeId, key, type, scope, target, valueLength, value)
                // Update valueLength to match actual data length to avoid the error
                int actualLength = data.Length;
                await ServiceProvider.GetOrCreate<DataStoreService>()
                    .Set(placeId, key, type, scope, target, actualLength, data);

            
                return new
                {
                    data = data,
                };
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.GamePersistence, $"[error] persistence/set failed: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }
    }
}