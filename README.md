# Azure Cloud-Native FileProcessor

Bu proje, Azure üzerinden gelen dosyaları takip eden ve verileri Azure Cosmos DB'ye işleyen bir Azure Functions uygulamasıdır.

## Teknolojiler
* **Dil:** C#
* **Platform:** Microsoft Azure
* **Servisler:** Azure Functions, Azure Cosmos DB
* **Geliştirme Araçları:** VS Code, Git

## Proje Yapısı
* `BlobOkuyucu.cs`: Dosyaların sisteme girişini takip eden tetikleyici (trigger) fonksiyonu.
* `GetFiles.cs`: Cosmos DB üzerindeki verilerin listelenmesi ve yönetilmesi için kullanılan kodlar.
* `index.html`: Uygulamanın verilerini görüntülemek için kullanılan dashboard arayüzü.
* `host.json`: Azure Function projesinin genel yapılandırma ayarları.
* `DosyaIsleyici.csproj`: Projenin bağımlılıklarını ve .NET yapılandırmasını içeren dosya.
