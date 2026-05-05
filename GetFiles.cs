using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DosyaIsleyici
{
    // Veri yapısını uyarısız ve net bir şekilde tanımlıyoruz
    public class FileRecord
    {
        [JsonProperty("id")]
        public string? id { get; set; } // '?' işareti null uyarısını engeller

        [JsonProperty("DosyaAdi")]
        public string? DosyaAdi { get; set; }

        [JsonProperty("Boyut")]
        public long Boyut { get; set; }

        [JsonProperty("Tur")]
        public string? Tur { get; set; }

        [JsonProperty("IslemZamani")]
        public DateTime IslemZamani { get; set; }
    }

    public class GetFiles
    {
        private readonly ILogger<GetFiles> _logger;
        public GetFiles(ILogger<GetFiles> logger) { _logger = logger; }

        [Function("GetProcessedFiles")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req)
        {
            _logger.LogInformation("Dashboard için veri çekme işlemi başlatıldı.");

            // Azure Cosmos DB Bağlantı Bilgileri
            string cosmosEndpoint = "https://dosya-db-buse.documents.azure.com:443/";
            string cosmosKey = "W1eRKVDq7mE4cwJe1PpAc1cE6wh1hcsXpZXY4Q4jkiAes4WHFINiisUEwWeezC7KTubsaYy9pUbPACDbFAsTWw=="; 

            try 
            {
                using (CosmosClient client = new CosmosClient(cosmosEndpoint, cosmosKey))
                {
                    // Veritabanı ve Container bilgilerini User Summary verilerine göre doğruladık
                    Container container = client.GetContainer("DosyaDB", "DosyaBilgileri");

                    // Verileri tarihe göre azalan sırada çekiyoruz
                    var query = "SELECT * FROM c ORDER BY c.IslemZamani DESC";
                    var iterator = container.GetItemQueryIterator<FileRecord>(new QueryDefinition(query));
                    var results = new List<FileRecord>();

                    while (iterator.HasMoreResults)
                    {
                        var response = await iterator.ReadNextAsync();
                        results.AddRange(response);
                    }

                    _logger.LogInformation($"{results.Count} adet kayıt başarıyla çekildi.");
                    return new OkObjectResult(results);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Veri çekme hatası: {ex.Message}");
                return new StatusCodeResult(StatusCodes.Status500InternalServerError);
            }
        }
    }
}