using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Azure.Cosmos;
using System.Text;

namespace DosyaIsleyici
{
    public class BlobOkuyucu
    {
        private readonly ILogger<BlobOkuyucu> _logger;
        public BlobOkuyucu(ILogger<BlobOkuyucu> logger) { _logger = logger; }

        [Function("BlobListele")]
        public async Task Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer)
        {
            _logger.LogInformation("--- Fonksiyon Kontrol İçin Uyandı ---");
            
            try 
            {
                // 1. KEY VAULT BAĞLANTISI
                var vaultUri = new Uri("https://dosyakasa01.vault.azure.net/");
                // Sunumda "DefaultAzureCredential sayesinde şifreleri kodun içine yazmadan güvenle çekiyoruz" diyebilirsin.
                var secretClient = new SecretClient(vaultUri, new DefaultAzureCredential());

                // 2. ŞİFRELERİ ÇEKME
                string storageConn = secretClient.GetSecret("StorageConn").Value.Value;
                string cosmosKey = secretClient.GetSecret("CosmosKey").Value.Value;
                string cosmosEndpoint = "https://dosya-db-buse.documents.azure.com:443/"; 

                // 3. İSTEMCİLERİ BAŞLAT
                BlobServiceClient blobClient = new BlobServiceClient(storageConn);
                CosmosClient cosmosClient = new CosmosClient(cosmosEndpoint, cosmosKey);
                
                Container dbContainer = cosmosClient.GetContainer("DosyaDB", "DosyaBilgileri");
                BlobContainerClient kaynak = blobClient.GetBlobContainerClient("yuklenenler");
                
                // Klasördeki blob'ları listele
                var blobs = kaynak.GetBlobsAsync(new GetBlobsOptions { Traits = BlobTraits.Metadata });
                int dosyaSayisi = 0;

                await foreach (BlobItem blob in blobs)
                {
                    dosyaSayisi++;
                    _logger.LogInformation($"[İŞLEM BAŞLADI] Dosya Bulundu: {blob.Name}");

                    try 
                    {
                        BlobClient bClient = kaynak.GetBlobClient(blob.Name);
                        var props = await bClient.GetPropertiesAsync();

                        // COSMOS DB KAYDI (Frontend için tüm bilgileri ekliyoruz)
                        var dosyaVerisi = new {
                            id = Guid.NewGuid().ToString(),
                            DosyaAdi = blob.Name,
                            Boyut = props.Value.ContentLength,
                            Tur = Path.GetExtension(blob.Name),
                            IslemZamani = DateTime.UtcNow,
                            Durum = "Islendi" // Frontend'de "İşlendi" ikonu göstermek için
                        };

                        await dbContainer.CreateItemAsync(dosyaVerisi, new PartitionKey(dosyaVerisi.id));
                        _logger.LogInformation($"> {blob.Name} bilgileri Cosmos DB'ye yazıldı.");

                        // TAŞIMA İŞLEMİ (PDF ise belgelere, değilse arşive)
                        string hedef = blob.Name.EndsWith(".pdf") ? "belgeler" : "arsiv";
                        BlobContainerClient hContainer = blobClient.GetBlobContainerClient(hedef);
                        await hContainer.CreateIfNotExistsAsync();
                        
                        var copyOp = await hContainer.GetBlobClient(blob.Name).StartCopyFromUriAsync(bClient.Uri);
                        _logger.LogInformation($"> {blob.Name} şuraya taşınıyor: {hedef}");

                        // Silme işlemi
                        await bClient.DeleteIfExistsAsync();
                        _logger.LogInformation($"[TAMAMLANDI] {blob.Name} başarıyla işlendi ve yuklenenler'den silindi.");
                    }
                    catch (Exception innerEx)
                    {
                        _logger.LogError($"[DOSYA HATASI] {blob.Name} işlenirken hata: {innerEx.Message}");
                    }
                }

                if(dosyaSayisi == 0) {
                    _logger.LogInformation("Kontrol edildi: İşlenecek yeni dosya yok.");
                }
            }
            catch (Exception ex) 
            { 
                _logger.LogError($"!!! KRİTİK HATA !!! : {ex.Message}"); 
                if (ex.InnerException != null) {
                    _logger.LogError($"Detay: {ex.InnerException.Message}");
                }
            }
        }
    }
}