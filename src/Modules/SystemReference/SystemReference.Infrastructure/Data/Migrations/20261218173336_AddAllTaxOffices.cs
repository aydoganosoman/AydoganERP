using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAllTaxOffices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "system",
                table: "tax_offices",
                columns: new[] { "Code", "CityName", "CityPlateCode", "Name" },
                values: new object[,]
                {
                    { "002260", "Adıyaman", "02", "Adıyaman" },
                    { "002261", "Adıyaman", "02", "Kahta" },
                    { "002262", "Adıyaman", "02", "Besni" },
                    { "002263", "Adıyaman", "02", "Gölbaşı" },
                    { "002264", "Adıyaman", "02", "Çelikhan" },
                    { "002265", "Adıyaman", "02", "Sincik" },
                    { "002266", "Adıyaman", "02", "Karakuş" },
                    { "003201", "Afyonkarahisar", "03", "Tınaztepe" },
                    { "003202", "Afyonkarahisar", "03", "Çay" },
                    { "003260", "Afyonkarahisar", "03", "Dinar" },
                    { "003261", "Afyonkarahisar", "03", "Bolvadin" },
                    { "003262", "Afyonkarahisar", "03", "Emirdağ" },
                    { "003263", "Afyonkarahisar", "03", "Sandıklı" },
                    { "003264", "Afyonkarahisar", "03", "İscehisar" },
                    { "003265", "Afyonkarahisar", "03", "Sinanpaşa" },
                    { "003266", "Afyonkarahisar", "03", "Şuhut" },
                    { "003267", "Afyonkarahisar", "03", "İhsaniye" },
                    { "003268", "Afyonkarahisar", "03", "Sultandağı" },
                    { "003269", "Afyonkarahisar", "03", "Çobanlar" },
                    { "003270", "Afyonkarahisar", "03", "Dazkırı" },
                    { "003271", "Afyonkarahisar", "03", "Başmakçı" },
                    { "003272", "Afyonkarahisar", "03", "Evciler" },
                    { "003273", "Afyonkarahisar", "03", "Çiğiltepe" },
                    { "003280", "Afyonkarahisar", "03", "Kocatepe" },
                    { "004260", "Ağrı", "04", "Ağrı" },
                    { "004261", "Ağrı", "04", "Doğubeyazıt" },
                    { "004262", "Ağrı", "04", "Patnos" },
                    { "004263", "Ağrı", "04", "Diyadin" },
                    { "004264", "Ağrı", "04", "Eleşkirt" },
                    { "004265", "Ağrı", "04", "Tutak" },
                    { "004266", "Ağrı", "04", "İshakpaşa" },
                    { "005260", "Amasya", "05", "Amasya" },
                    { "005261", "Amasya", "05", "Merzifon" },
                    { "005262", "Amasya", "05", "Gümüşhacıköy" },
                    { "005263", "Amasya", "05", "Taşova" },
                    { "005264", "Amasya", "05", "Suluova" },
                    { "005265", "Amasya", "05", "Göynücek" },
                    { "008260", "Artvin", "08", "Artvin" },
                    { "008261", "Artvin", "08", "Hopa" },
                    { "008262", "Artvin", "08", "Arhavi" },
                    { "008263", "Artvin", "08", "Borçka" },
                    { "008264", "Artvin", "08", "Yusufeli" },
                    { "008265", "Artvin", "08", "Şavşat" },
                    { "008266", "Artvin", "08", "Ardanuç" },
                    { "009201", "Aydın", "09", "Efeler" },
                    { "009260", "Aydın", "09", "Nazilli" },
                    { "009261", "Aydın", "09", "Söke" },
                    { "009262", "Aydın", "09", "Çine" },
                    { "009263", "Aydın", "09", "Germencik" },
                    { "009265", "Aydın", "09", "Kuşadası" },
                    { "009280", "Aydın", "09", "Güzelhisar" },
                    { "009281", "Aydın", "09", "Didim" },
                    { "009282", "Aydın", "09", "İncirliova" },
                    { "009283", "Aydın", "09", "Kuyucak" },
                    { "009284", "Aydın", "09", "Bozdoğan" },
                    { "009285", "Aydın", "09", "Sultanhisar" },
                    { "009286", "Aydın", "09", "Karacasu" },
                    { "009287", "Aydın", "09", "Koçarlı" },
                    { "009288", "Aydın", "09", "Buharkent" },
                    { "009289", "Aydın", "09", "Köşk" },
                    { "009290", "Aydın", "09", "Yenipazar" },
                    { "009291", "Aydın", "09", "Karpuzlu" },
                    { "010201", "Balıkesir", "10", "Karesi" },
                    { "010260", "Balıkesir", "10", "Ayvalık" },
                    { "010261", "Balıkesir", "10", "Bandırma" },
                    { "010262", "Balıkesir", "10", "Burhaniye" },
                    { "010263", "Balıkesir", "10", "Edremit" },
                    { "010264", "Balıkesir", "10", "Gönen" },
                    { "010265", "Balıkesir", "10", "Susurluk" },
                    { "010266", "Balıkesir", "10", "Erdek" },
                    { "010267", "Balıkesir", "10", "Bigadiç" },
                    { "010268", "Balıkesir", "10", "Sındırgı" },
                    { "010269", "Balıkesir", "10", "Dursunbey" },
                    { "010270", "Balıkesir", "10", "Gömeç" },
                    { "010271", "Balıkesir", "10", "Havran" },
                    { "010272", "Balıkesir", "10", "İvrindi" },
                    { "010273", "Balıkesir", "10", "Manyas" },
                    { "010274", "Balıkesir", "10", "Kepsut" },
                    { "010275", "Balıkesir", "10", "Marmara" },
                    { "010276", "Balıkesir", "10", "Savaştepe" },
                    { "010277", "Balıkesir", "10", "Koca Seyit" },
                    { "010280", "Balıkesir", "10", "Kurtdereli" },
                    { "011260", "Bilecik", "11", "Bilecik" },
                    { "011261", "Bilecik", "11", "Bozüyük" },
                    { "011262", "Bilecik", "11", "Osmaneli" },
                    { "011263", "Bilecik", "11", "Söğüt" },
                    { "011264", "Bilecik", "11", "Gölpazarı" },
                    { "011265", "Bilecik", "11", "Kayı" },
                    { "012260", "Bingöl", "12", "Bingöl" },
                    { "012261", "Bingöl", "12", "Solhan" },
                    { "012262", "Bingöl", "12", "Genç" },
                    { "012263", "Bingöl", "12", "Karlıova" },
                    { "012264", "Bingöl", "12", "Yüzen Ada" },
                    { "013260", "Bitlis", "13", "Bitlis" },
                    { "013261", "Bitlis", "13", "Tatvan" },
                    { "013262", "Bitlis", "13", "Ahlat" },
                    { "013263", "Bitlis", "13", "Güroymak" },
                    { "013264", "Bitlis", "13", "Hizan" },
                    { "013265", "Bitlis", "13", "Adilcevaz" },
                    { "014260", "Bolu", "14", "Bolu" },
                    { "014262", "Bolu", "14", "Gerede" },
                    { "014263", "Bolu", "14", "Göynük" },
                    { "014264", "Bolu", "14", "Mudurnu" },
                    { "014265", "Bolu", "14", "Mengen" },
                    { "014266", "Bolu", "14", "Yeniçağa" },
                    { "014267", "Bolu", "14", "Köroğlu" },
                    { "015260", "Burdur", "15", "Burdur" },
                    { "015261", "Burdur", "15", "Bucak" },
                    { "015262", "Burdur", "15", "Gölhisar" },
                    { "015263", "Burdur", "15", "Çavdır" },
                    { "015264", "Burdur", "15", "Yeşilova" },
                    { "015265", "Burdur", "15", "Tefenni" },
                    { "015266", "Burdur", "15", "Karamanlı" },
                    { "015267", "Burdur", "15", "Salda" },
                    { "017260", "Çanakkale", "17", "Çanakkale" },
                    { "017261", "Çanakkale", "17", "Biga" },
                    { "017262", "Çanakkale", "17", "Çan" },
                    { "017263", "Çanakkale", "17", "Gelibolu" },
                    { "017264", "Çanakkale", "17", "Ayvacık" },
                    { "017265", "Çanakkale", "17", "Ezine" },
                    { "017266", "Çanakkale", "17", "Lapseki" },
                    { "017267", "Çanakkale", "17", "Gökçeada" },
                    { "017268", "Çanakkale", "17", "Bayramiç" },
                    { "017269", "Çanakkale", "17", "Yenice" },
                    { "017270", "Çanakkale", "17", "Eceabat" },
                    { "017271", "Çanakkale", "17", "Bozcaada" },
                    { "018260", "Çankırı", "18", "Çankırı" },
                    { "018261", "Çankırı", "18", "Çerkeş" },
                    { "018262", "Çankırı", "18", "Ilgaz" },
                    { "018263", "Çankırı", "18", "Orta" },
                    { "018264", "Çankırı", "18", "Şabanözü" },
                    { "018265", "Çankırı", "18", "Karatekin" },
                    { "019260", "Çorum", "19", "Çorum" },
                    { "019261", "Çorum", "19", "Sungurlu" },
                    { "019262", "Çorum", "19", "Hasanpaşa" },
                    { "019263", "Çorum", "19", "Osmancık" },
                    { "019264", "Çorum", "19", "İskilip" },
                    { "019265", "Çorum", "19", "Alaca" },
                    { "019266", "Çorum", "19", "Kargı" },
                    { "019267", "Çorum", "19", "Mecitözü" },
                    { "019268", "Çorum", "19", "Bayat" },
                    { "019269", "Çorum", "19", "Akşemseddin" },
                    { "020201", "Denizli", "20", "Saraylar" },
                    { "020202", "Denizli", "20", "Çınar" },
                    { "020203", "Denizli", "20", "Gökpınar" },
                    { "020250", "Denizli", "20", "Denizli İhtisas" },
                    { "020260", "Denizli", "20", "Sarayköy" },
                    { "020261", "Denizli", "20", "Acıpayam" },
                    { "020262", "Denizli", "20", "Tavas" },
                    { "020263", "Denizli", "20", "Buldan" },
                    { "020264", "Denizli", "20", "Çal" },
                    { "020265", "Denizli", "20", "Çivril" },
                    { "020266", "Denizli", "20", "Honaz" },
                    { "020267", "Denizli", "20", "Kale" },
                    { "020268", "Denizli", "20", "Serinhisar" },
                    { "020269", "Denizli", "20", "Çameli" },
                    { "020270", "Denizli", "20", "Babadağ" },
                    { "020271", "Denizli", "20", "Bozkurt" },
                    { "020272", "Denizli", "20", "Çardak" },
                    { "020273", "Denizli", "20", "Güney" },
                    { "020274", "Denizli", "20", "Bekilli" },
                    { "020275", "Denizli", "20", "Bayramyeri" },
                    { "020280", "Denizli", "20", "Pamukkale" },
                    { "021251", "Diyarbakır", "21", "Gökalp" },
                    { "021281", "Diyarbakır", "21", "Süleymannazif" },
                    { "021282", "Diyarbakır", "21", "C.Sıtkı Tarancı" },
                    { "021283", "Diyarbakır", "21", "Ergani" },
                    { "021284", "Diyarbakır", "21", "Bismil" },
                    { "021285", "Diyarbakır", "21", "Silvan" },
                    { "021286", "Diyarbakır", "21", "Çınar" },
                    { "021287", "Diyarbakır", "21", "Çermik" },
                    { "021288", "Diyarbakır", "21", "Hani" },
                    { "021289", "Diyarbakır", "21", "Lice" },
                    { "021290", "Diyarbakır", "21", "Kayapınar" },
                    { "022201", "Edirne", "22", "Arda" },
                    { "022260", "Edirne", "22", "Kırkpınar" },
                    { "022261", "Edirne", "22", "Keşan" },
                    { "022262", "Edirne", "22", "Uzunköprü" },
                    { "022263", "Edirne", "22", "Havsa" },
                    { "022264", "Edirne", "22", "İpsala" },
                    { "022265", "Edirne", "22", "Enez" },
                    { "022266", "Edirne", "22", "Meriç" },
                    { "022267", "Edirne", "22", "Tunca" },
                    { "023201", "Elazığ", "23", "Harput" },
                    { "023280", "Elazığ", "23", "Hazar" },
                    { "023281", "Elazığ", "23", "Karakoçan" },
                    { "023282", "Elazığ", "23", "Kovancılar" },
                    { "023283", "Elazığ", "23", "Palu" },
                    { "023284", "Elazığ", "23", "Elazığ" },
                    { "024260", "Erzincan", "24", "Fevzipaşa" },
                    { "024261", "Erzincan", "24", "Tercan" },
                    { "024262", "Erzincan", "24", "Ergan" },
                    { "025251", "Erzurum", "25", "Aziziye" },
                    { "025252", "Erzurum", "25", "Oltu" },
                    { "025280", "Erzurum", "25", "Kazımkarabekir" },
                    { "025281", "Erzurum", "25", "Horasan" },
                    { "025282", "Erzurum", "25", "Pasinler" },
                    { "025283", "Erzurum", "25", "Aşkale" },
                    { "025284", "Erzurum", "25", "Hınıs" },
                    { "025285", "Erzurum", "25", "İspir" },
                    { "025286", "Erzurum", "25", "Karayazı" },
                    { "025287", "Erzurum", "25", "Palandöken" },
                    { "028260", "Giresun", "28", "Giresun" },
                    { "028261", "Giresun", "28", "Bulancak" },
                    { "028262", "Giresun", "28", "Tirebolu" },
                    { "028263", "Giresun", "28", "Görele" },
                    { "028264", "Giresun", "28", "Espiye" },
                    { "028265", "Giresun", "28", "Dereli" },
                    { "028266", "Giresun", "28", "Keşap" },
                    { "028267", "Giresun", "28", "Şebinkarahisar" },
                    { "028268", "Giresun", "28", "Eynesil" },
                    { "028269", "Giresun", "28", "Piraziz" },
                    { "028270", "Giresun", "28", "Yağlıdere" },
                    { "028271", "Giresun", "28", "Ada" },
                    { "029260", "Gümüşhane", "29", "Gümüşhane" },
                    { "029261", "Gümüşhane", "29", "Kelkit" },
                    { "029262", "Gümüşhane", "29", "Şiran" },
                    { "029263", "Gümüşhane", "29", "Torul" },
                    { "029264", "Gümüşhane", "29", "Kürtün" },
                    { "030260", "Hakkari", "30", "Hakkari" },
                    { "030261", "Hakkari", "30", "Yüksekova" },
                    { "030262", "Hakkari", "30", "Şemdinli" },
                    { "031201", "Hatay", "31", "23 Temmuz" },
                    { "031202", "Hatay", "31", "Sahil" },
                    { "031203", "Hatay", "31", "Antakya" },
                    { "031260", "Hatay", "31", "Dörtyol" },
                    { "031261", "Hatay", "31", "Kırıkhan" },
                    { "031262", "Hatay", "31", "Reyhanlı" },
                    { "031263", "Hatay", "31", "Samandağ" },
                    { "031264", "Hatay", "31", "Hassa" },
                    { "031265", "Hatay", "31", "Yayladağı" },
                    { "031267", "Hatay", "31", "Altınözü" },
                    { "031268", "Hatay", "31", "Belen" },
                    { "031280", "Hatay", "31", "Şükrükanatlı" },
                    { "031281", "Hatay", "31", "Akdeniz" },
                    { "031282", "Hatay", "31", "Erzin" },
                    { "031283", "Hatay", "31", "Kumlu" },
                    { "031290", "Hatay", "31", "Asım Gündüz" },
                    { "032201", "Isparta", "32", "Davraz" },
                    { "032260", "Isparta", "32", "Kaymakkapı" },
                    { "032261", "Isparta", "32", "Eğirdir" },
                    { "032262", "Isparta", "32", "Yalvaç" },
                    { "032263", "Isparta", "32", "Şarkikaraağaç" },
                    { "032264", "Isparta", "32", "Keçiborlu" },
                    { "032265", "Isparta", "32", "Senirkent" },
                    { "032266", "Isparta", "32", "Gelendost" },
                    { "032267", "Isparta", "32", "Gülkent" },
                    { "033201", "Mersin", "33", "Erdemli" },
                    { "033202", "Mersin", "33", "Silifke" },
                    { "033203", "Mersin", "33", "Anamur" },
                    { "033204", "Mersin", "33", "Kızılmurat" },
                    { "033205", "Mersin", "33", "Şehitkerim" },
                    { "033250", "Mersin", "33", "İstiklal" },
                    { "033252", "Mersin", "33", "Uray" },
                    { "033254", "Mersin", "33", "Liman" },
                    { "033255", "Mersin", "33", "Toros" },
                    { "033256", "Mersin", "33", "Mersin İhtisas" },
                    { "033257", "Mersin", "33", "Mut" },
                    { "033258", "Mersin", "33", "Bozyazı" },
                    { "033259", "Mersin", "33", "Gülnar" },
                    { "033260", "Mersin", "33", "Aydıncık" },
                    { "036260", "Kars", "36", "Kars" },
                    { "036261", "Kars", "36", "Sarıkamış" },
                    { "036262", "Kars", "36", "Kağızman" },
                    { "036263", "Kars", "36", "Selim" },
                    { "036264", "Kars", "36", "Kafkas" },
                    { "037260", "Kastamonu", "37", "Kastamonu" },
                    { "037261", "Kastamonu", "37", "Tosya" },
                    { "037262", "Kastamonu", "37", "Taşköprü" },
                    { "037263", "Kastamonu", "37", "Cide" },
                    { "037264", "Kastamonu", "37", "İnebolu" },
                    { "037265", "Kastamonu", "37", "Araç" },
                    { "037266", "Kastamonu", "37", "Devrekani" },
                    { "037267", "Kastamonu", "37", "Azdavay" },
                    { "037268", "Kastamonu", "37", "Bozkurt" },
                    { "037269", "Kastamonu", "37", "Daday" },
                    { "037270", "Kastamonu", "37", "Atabey" },
                    { "039260", "Kırklareli", "39", "Kırklareli" },
                    { "039261", "Kırklareli", "39", "Lüleburgaz" },
                    { "039262", "Kırklareli", "39", "Babaeski" },
                    { "039263", "Kırklareli", "39", "Pınarhisar" },
                    { "039264", "Kırklareli", "39", "Vize" },
                    { "039265", "Kırklareli", "39", "Demirköy" },
                    { "039266", "Kırklareli", "39", "Kırk Şehitler" },
                    { "040260", "Kırşehir", "40", "Kırşehir" },
                    { "040261", "Kırşehir", "40", "Kaman" },
                    { "040262", "Kırşehir", "40", "Mucur" },
                    { "040263", "Kırşehir", "40", "Çiçekdağı" },
                    { "040264", "Kırşehir", "40", "Cacabey" },
                    { "043201", "Kütahya", "43", "30 Ağustos" },
                    { "043260", "Kütahya", "43", "Gediz" },
                    { "043261", "Kütahya", "43", "Simav" },
                    { "043262", "Kütahya", "43", "Tavşanlı" },
                    { "043263", "Kütahya", "43", "Emet" },
                    { "043264", "Kütahya", "43", "Altıntaş" },
                    { "043265", "Kütahya", "43", "Domaniç" },
                    { "043266", "Kütahya", "43", "Hisarcık" },
                    { "043267", "Kütahya", "43", "Çaltepe" },
                    { "043280", "Kütahya", "43", "Çinili" },
                    { "044251", "Malatya", "44", "Fırat" },
                    { "044252", "Malatya", "44", "Beydağı" },
                    { "044253", "Malatya", "44", "Doğanşehir" },
                    { "044254", "Malatya", "44", "Darende" },
                    { "044255", "Malatya", "44", "Akçadağ" },
                    { "044256", "Malatya", "44", "Arapgir" },
                    { "044257", "Malatya", "44", "Hekimhan" },
                    { "044258", "Malatya", "44", "Battalgazi" },
                    { "045201", "Manisa", "45", "Akhisar" },
                    { "045202", "Manisa", "45", "Alaşehir" },
                    { "045203", "Manisa", "45", "Demirci" },
                    { "045204", "Manisa", "45", "Kırkağaç" },
                    { "045205", "Manisa", "45", "Salihli Adil Oral" },
                    { "045206", "Manisa", "45", "Sarıgöl" },
                    { "045207", "Manisa", "45", "Saruhanlı" },
                    { "045208", "Manisa", "45", "Soma" },
                    { "045209", "Manisa", "45", "Turgutlu" },
                    { "045210", "Manisa", "45", "Gördes" },
                    { "045211", "Manisa", "45", "Kula" },
                    { "045250", "Manisa", "45", "Manisa İhtisas" },
                    { "045251", "Manisa", "45", "Şehit Cihan Güneş" },
                    { "045252", "Manisa", "45", "Mesir" },
                    { "045253", "Manisa", "45", "Ahmetli" },
                    { "045254", "Manisa", "45", "Gölmarmara" },
                    { "045255", "Manisa", "45", "Selendi" },
                    { "045256", "Manisa", "45", "Köprübaşı" },
                    { "046201", "Kahramanmaraş", "46", "Aslanbey" },
                    { "046260", "Kahramanmaraş", "46", "Elbistan" },
                    { "046261", "Kahramanmaraş", "46", "Afşin" },
                    { "046262", "Kahramanmaraş", "46", "Pazarcık" },
                    { "046263", "Kahramanmaraş", "46", "Andırın" },
                    { "046264", "Kahramanmaraş", "46", "Göksun" },
                    { "046265", "Kahramanmaraş", "46", "Türkoğlu" },
                    { "046266", "Kahramanmaraş", "46", "Çağlayancerit" },
                    { "046267", "Kahramanmaraş", "46", "Nurhak" },
                    { "046280", "Kahramanmaraş", "46", "Aksu" },
                    { "047260", "Mardin", "47", "Mardin" },
                    { "047261", "Mardin", "47", "Kızıltepe" },
                    { "047262", "Mardin", "47", "Nusaybin" },
                    { "047263", "Mardin", "47", "Midyat" },
                    { "047264", "Mardin", "47", "Derik" },
                    { "047265", "Mardin", "47", "Mazıdağı" },
                    { "047266", "Mardin", "47", "Ömerli" },
                    { "047268", "Mardin", "47", "Savur" },
                    { "047269", "Mardin", "47", "Dargeçit" },
                    { "048260", "Muğla", "48", "Muğla" },
                    { "048261", "Muğla", "48", "Bodrum" },
                    { "048262", "Muğla", "48", "Fethiye" },
                    { "048263", "Muğla", "48", "Köyceğiz" },
                    { "048264", "Muğla", "48", "Milas" },
                    { "048265", "Muğla", "48", "Marmaris" },
                    { "048266", "Muğla", "48", "Yatağan" },
                    { "048267", "Muğla", "48", "Ortaca" },
                    { "048268", "Muğla", "48", "Datça" },
                    { "048269", "Muğla", "48", "Dalaman" },
                    { "048270", "Muğla", "48", "Seydikemer" },
                    { "048271", "Muğla", "48", "Ula" },
                    { "048272", "Muğla", "48", "Kavaklıdere" },
                    { "049260", "Muş", "49", "Muş" },
                    { "049261", "Muş", "49", "Bulanık" },
                    { "049262", "Muş", "49", "Malazgirt" },
                    { "049263", "Muş", "49", "Varto" },
                    { "049264", "Muş", "49", "Hasköy" },
                    { "049265", "Muş", "49", "Korkut" },
                    { "050260", "Nevşehir", "50", "Nevşehir" },
                    { "050261", "Nevşehir", "50", "Ürgüp" },
                    { "050262", "Nevşehir", "50", "Derinkuyu" },
                    { "050263", "Nevşehir", "50", "Avanos" },
                    { "050264", "Nevşehir", "50", "Gülşehir" },
                    { "050265", "Nevşehir", "50", "Hacıbektaş" },
                    { "050266", "Nevşehir", "50", "Acıgöl" },
                    { "050267", "Nevşehir", "50", "Kozaklı" },
                    { "051260", "Niğde", "51", "Niğde" },
                    { "051262", "Niğde", "51", "Bor" },
                    { "051263", "Niğde", "51", "Ulukışla" },
                    { "051264", "Niğde", "51", "Çiftlik" },
                    { "051265", "Niğde", "51", "Altunhisar" },
                    { "051266", "Niğde", "51", "Çamardı" },
                    { "052201", "Ordu", "52", "Boztepe" },
                    { "052260", "Ordu", "52", "Köprübaşı" },
                    { "052261", "Ordu", "52", "Fatsa" },
                    { "052262", "Ordu", "52", "Ünye" },
                    { "052263", "Ordu", "52", "Gölköy" },
                    { "052264", "Ordu", "52", "Aybastı" },
                    { "052265", "Ordu", "52", "Korgan" },
                    { "052266", "Ordu", "52", "Kumru" },
                    { "052267", "Ordu", "52", "Perşembe" },
                    { "052268", "Ordu", "52", "Akkuş" },
                    { "052269", "Ordu", "52", "Çatalpınar" },
                    { "052270", "Ordu", "52", "Ulubey" },
                    { "052271", "Ordu", "52", "Gürgentepe" },
                    { "052272", "Ordu", "52", "Çaybaşı" },
                    { "052273", "Ordu", "52", "Kabataş" },
                    { "052274", "Ordu", "52", "Altınordu" },
                    { "053201", "Rize", "53", "Kaçkar" },
                    { "053260", "Rize", "53", "Yeşilçay" },
                    { "053261", "Rize", "53", "Çayeli" },
                    { "053262", "Rize", "53", "Pazar" },
                    { "053263", "Rize", "53", "Ardeşen" },
                    { "053264", "Rize", "53", "Fındıklı" },
                    { "053265", "Rize", "53", "Çamlıhemşin" },
                    { "053266", "Rize", "53", "Rize" },
                    { "054201", "Sakarya", "54", "Akyazı" },
                    { "054202", "Sakarya", "54", "Geyve" },
                    { "054203", "Sakarya", "54", "Hendek" },
                    { "054204", "Sakarya", "54", "Karasu" },
                    { "054250", "Sakarya", "54", "Sakarya İhtisas" },
                    { "054251", "Sakarya", "54", "Gümrükönü" },
                    { "054252", "Sakarya", "54", "Ali Fuat Cebesoy" },
                    { "054253", "Sakarya", "54", "Sapanca" },
                    { "054254", "Sakarya", "54", "Pamukova" },
                    { "054255", "Sakarya", "54", "Kaynarca" },
                    { "054256", "Sakarya", "54", "Kocaali" },
                    { "054257", "Sakarya", "54", "Karapürçek" },
                    { "055202", "Samsun", "55", "Bafra" },
                    { "055203", "Samsun", "55", "Çarşamba" },
                    { "055204", "Samsun", "55", "Terme" },
                    { "055205", "Samsun", "55", "Havza" },
                    { "055251", "Samsun", "55", "19 Mayıs" },
                    { "055252", "Samsun", "55", "Gaziler" },
                    { "055253", "Samsun", "55", "Kavak" },
                    { "055254", "Samsun", "55", "19 Mayıs Ballıca" },
                    { "055255", "Samsun", "55", "Salıpazarı" },
                    { "055256", "Samsun", "55", "Alaçam" },
                    { "055257", "Samsun", "55", "Ladik" },
                    { "055258", "Samsun", "55", "Asarcık" },
                    { "055259", "Samsun", "55", "Yakakent" },
                    { "055290", "Samsun", "55", "Zafer" },
                    { "055291", "Samsun", "55", "Vezirköprü" },
                    { "056260", "Siirt", "56", "Siirt" },
                    { "056261", "Siirt", "56", "Kurtalan" },
                    { "056262", "Siirt", "56", "Baykan" },
                    { "056263", "Siirt", "56", "Deliklitaş" },
                    { "057260", "Sinop", "57", "Sinop" },
                    { "057261", "Sinop", "57", "Boyabat" },
                    { "057262", "Sinop", "57", "Gerze" },
                    { "057263", "Sinop", "57", "Ayancık" },
                    { "057264", "Sinop", "57", "Türkeli" },
                    { "057265", "Sinop", "57", "Durağan" },
                    { "057266", "Sinop", "57", "Erfelek" },
                    { "058201", "Sivas", "58", "Kale" },
                    { "058260", "Sivas", "58", "Şarkışla" },
                    { "058261", "Sivas", "58", "Suşehri" },
                    { "058262", "Sivas", "58", "Yıldızeli" },
                    { "058263", "Sivas", "58", "Kangal" },
                    { "058264", "Sivas", "58", "Zara" },
                    { "058265", "Sivas", "58", "Gemerek" },
                    { "058266", "Sivas", "58", "Gürün" },
                    { "058267", "Sivas", "58", "Divriği" },
                    { "058268", "Sivas", "58", "4 Eylül" },
                    { "058280", "Sivas", "58", "Site" },
                    { "059201", "Tekirdağ", "59", "Süleymanpaşa" },
                    { "059250", "Tekirdağ", "59", "Çorlu İhtisas" },
                    { "059260", "Tekirdağ", "59", "Namık Kemal" },
                    { "059261", "Tekirdağ", "59", "Çerkezköy" },
                    { "059262", "Tekirdağ", "59", "Çorlu" },
                    { "059263", "Tekirdağ", "59", "Hayrabolu" },
                    { "059264", "Tekirdağ", "59", "Malkara" },
                    { "059265", "Tekirdağ", "59", "Muratlı" },
                    { "059266", "Tekirdağ", "59", "Şarköy" },
                    { "059267", "Tekirdağ", "59", "Kapaklı" },
                    { "059268", "Tekirdağ", "59", "Saray" },
                    { "059269", "Tekirdağ", "59", "Marmaraereğlisi" },
                    { "060260", "Tokat", "60", "Tokat" },
                    { "060261", "Tokat", "60", "Erbaa" },
                    { "060262", "Tokat", "60", "Niksar" },
                    { "060263", "Tokat", "60", "Turhal" },
                    { "060264", "Tokat", "60", "Zile" },
                    { "060265", "Tokat", "60", "Reşadiye" },
                    { "060266", "Tokat", "60", "Almus" },
                    { "060267", "Tokat", "60", "Pazar" },
                    { "060268", "Tokat", "60", "Topçam" },
                    { "061201", "Trabzon", "61", "Hızırbey" },
                    { "061260", "Trabzon", "61", "Akçaabat" },
                    { "061261", "Trabzon", "61", "Of" },
                    { "061262", "Trabzon", "61", "Vakfıkebir" },
                    { "061280", "Trabzon", "61", "Karadeniz" },
                    { "061281", "Trabzon", "61", "Araklı" },
                    { "061282", "Trabzon", "61", "Yomra" },
                    { "061283", "Trabzon", "61", "Sürmene" },
                    { "061284", "Trabzon", "61", "Arsin" },
                    { "061285", "Trabzon", "61", "Çaykara" },
                    { "061286", "Trabzon", "61", "Maçka" },
                    { "061287", "Trabzon", "61", "Beşikdüzü" },
                    { "061288", "Trabzon", "61", "Çarşıbaşı" },
                    { "061289", "Trabzon", "61", "Tonya" },
                    { "061290", "Trabzon", "61", "Şalpazarı" },
                    { "061291", "Trabzon", "61", "Düzköy" },
                    { "061292", "Trabzon", "61", "Ortahisar" },
                    { "062260", "Tunceli", "62", "Tunceli" },
                    { "062261", "Tunceli", "62", "Munzur" },
                    { "063201", "Şanlıurfa", "63", "Şehitlik" },
                    { "063260", "Şanlıurfa", "63", "Siverek" },
                    { "063261", "Şanlıurfa", "63", "Viranşehir" },
                    { "063262", "Şanlıurfa", "63", "Birecik" },
                    { "063263", "Şanlıurfa", "63", "Suruç" },
                    { "063280", "Şanlıurfa", "63", "Topçumeydanı" },
                    { "063281", "Şanlıurfa", "63", "Göbeklitepe" },
                    { "063282", "Şanlıurfa", "63", "Ceylanpınar" },
                    { "063283", "Şanlıurfa", "63", "Akçakale" },
                    { "063284", "Şanlıurfa", "63", "Hilvan" },
                    { "063285", "Şanlıurfa", "63", "Bozova" },
                    { "063286", "Şanlıurfa", "63", "Halfeti" },
                    { "063287", "Şanlıurfa", "63", "Harran" },
                    { "064260", "Uşak", "64", "Uşak" },
                    { "064261", "Uşak", "64", "Banaz" },
                    { "064262", "Uşak", "64", "Eşme" },
                    { "064263", "Uşak", "64", "Sivaslı" },
                    { "064264", "Uşak", "64", "Ulubey" },
                    { "064265", "Uşak", "64", "Karahallı" },
                    { "065201", "Van", "65", "Erciş" },
                    { "065202", "Van", "65", "Edremit" },
                    { "065260", "Van", "65", "Van" },
                    { "065261", "Van", "65", "Özalp" },
                    { "065262", "Van", "65", "Çaldıran" },
                    { "065263", "Van", "65", "Muradiye" },
                    { "065264", "Van", "65", "Gevaş" },
                    { "065265", "Van", "65", "Gürpınar" },
                    { "065266", "Van", "65", "Başkale" },
                    { "065267", "Van", "65", "Akdamar" },
                    { "066260", "Yozgat", "66", "Yozgat" },
                    { "066261", "Yozgat", "66", "Boğazlıyan" },
                    { "066262", "Yozgat", "66", "Sorgun" },
                    { "066263", "Yozgat", "66", "Yerköy" },
                    { "066264", "Yozgat", "66", "Akdağmadeni" },
                    { "066265", "Yozgat", "66", "Şefaatli" },
                    { "066266", "Yozgat", "66", "Sarıkaya" },
                    { "066267", "Yozgat", "66", "Çekerek" },
                    { "066268", "Yozgat", "66", "Çayıralan" },
                    { "066269", "Yozgat", "66", "Aydıncık" },
                    { "066270", "Yozgat", "66", "Saraykent" },
                    { "066271", "Yozgat", "66", "Çamlık" },
                    { "067201", "Zonguldak", "67", "Uzunmehmet" },
                    { "067261", "Zonguldak", "67", "Karadeniz Ereğli" },
                    { "067263", "Zonguldak", "67", "Çaycuma" },
                    { "067264", "Zonguldak", "67", "Devrek" },
                    { "067265", "Zonguldak", "67", "Alaplı" },
                    { "067266", "Zonguldak", "67", "Gökçebey" },
                    { "067280", "Zonguldak", "67", "Karaelmas" },
                    { "068201", "Aksaray", "68", "Aksaray" },
                    { "068202", "Aksaray", "68", "Ortaköy" },
                    { "068203", "Aksaray", "68", "Eskil" },
                    { "068204", "Aksaray", "68", "Gülağaç" },
                    { "068205", "Aksaray", "68", "Ağaçören" },
                    { "068206", "Aksaray", "68", "Güzelyurt" },
                    { "068207", "Aksaray", "68", "Sultanhanı" },
                    { "069201", "Bayburt", "69", "Bayburt" },
                    { "070201", "Karaman", "70", "Karaman" },
                    { "070202", "Karaman", "70", "Ermenek" },
                    { "070203", "Karaman", "70", "Sarıveliler" },
                    { "070204", "Karaman", "70", "Larende" },
                    { "071201", "Kırıkkale", "71", "Irmak" },
                    { "071202", "Kırıkkale", "71", "Kaletepe" },
                    { "071203", "Kırıkkale", "71", "Keskin" },
                    { "071204", "Kırıkkale", "71", "Delice" },
                    { "071205", "Kırıkkale", "71", "Kırıkkale" },
                    { "072260", "Batman", "72", "Batman" },
                    { "072261", "Batman", "72", "Kozluk" },
                    { "072262", "Batman", "72", "Raman" },
                    { "073260", "Şırnak", "73", "Şırnak" },
                    { "073261", "Şırnak", "73", "Cizre" },
                    { "073262", "Şırnak", "73", "Silopi" },
                    { "073263", "Şırnak", "73", "Uludere" },
                    { "073264", "Şırnak", "73", "İdil" },
                    { "074260", "Bartın", "74", "Bartın" },
                    { "074261", "Bartın", "74", "Ulus" },
                    { "074262", "Bartın", "74", "Amasra" },
                    { "075201", "Ardahan", "75", "Ardahan" },
                    { "075202", "Ardahan", "75", "Göle" },
                    { "076201", "Iğdır", "76", "Iğdır" },
                    { "076202", "Iğdır", "76", "Tuzluca" },
                    { "076203", "Iğdır", "76", "Aras" },
                    { "077201", "Yalova", "77", "Yalova" },
                    { "077202", "Yalova", "77", "Çınarcık" },
                    { "077203", "Yalova", "77", "Altınova" },
                    { "077204", "Yalova", "77", "Armutlu" },
                    { "078201", "Karabük", "78", "Karabük" },
                    { "078202", "Karabük", "78", "Yenice" },
                    { "078203", "Karabük", "78", "Eskipazar" },
                    { "078260", "Karabük", "78", "Safranbolu" },
                    { "078261", "Karabük", "78", "Demirkent" },
                    { "079201", "Kilis", "79", "Kilis" },
                    { "080201", "Osmaniye", "80", "Osmaniye" },
                    { "080202", "Osmaniye", "80", "Düziçi" },
                    { "080203", "Osmaniye", "80", "Bahçe" },
                    { "080204", "Osmaniye", "80", "Toprakkale" },
                    { "080205", "Osmaniye", "80", "Amanos" },
                    { "080260", "Osmaniye", "80", "Kadirli" },
                    { "081260", "Düzce", "81", "Düzce" },
                    { "081261", "Düzce", "81", "Akçakoca" },
                    { "081262", "Düzce", "81", "Gölyaka" },
                    { "081263", "Düzce", "81", "Kaynaşlı" },
                    { "081264", "Düzce", "81", "Gümüşova" },
                    { "081265", "Düzce", "81", "Cumayeri" },
                    { "081266", "Düzce", "81", "Çilimli" },
                    { "081267", "Düzce", "81", "Yığılca" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "002266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003272");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003273");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "003280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "004266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "005265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "008266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009285");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009286");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009287");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009288");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009289");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009290");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "009291");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010272");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010273");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010274");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010275");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010276");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010277");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "010280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "011265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "012260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "012261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "012262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "012263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "012264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "013265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "014267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "015267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "017271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "018265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "019269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020272");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020273");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020274");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020275");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "020280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021285");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021286");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021287");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021288");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021289");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "021290");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "022267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "023284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "024260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "024261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "024262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025285");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025286");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "025287");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "028271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "029260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "029261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "029262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "029263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "029264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "030260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "030261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "030262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "031290");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "032267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033255");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033256");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033257");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033258");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033259");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "033260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "036260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "036261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "036262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "036263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "036264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "037270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "039266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "040260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "040261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "040262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "040263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "040264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "043280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044253");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044255");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044256");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044257");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "044258");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045206");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045207");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045208");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045209");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045210");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045211");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045253");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045255");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "045256");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "046280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "047269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "048272");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "049265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "050267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "051266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052272");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052273");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "052274");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "053266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054253");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054255");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054256");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "054257");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055251");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055253");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055255");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055256");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055257");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055258");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055259");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055290");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "055291");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "056260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "056261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "056262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "056263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "057266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "058280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "059269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "060268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061285");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061286");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061287");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061288");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061289");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061290");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061291");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "061292");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "062260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "062261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063281");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063282");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063283");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063284");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063285");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063286");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "063287");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "064265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "065267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066267");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066268");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066269");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066270");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "066271");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "067280");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068206");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "068207");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "069201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "070201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "070202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "070203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "070204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "071201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "071202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "071203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "071204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "071205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "072260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "072261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "072262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "073260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "073261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "073262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "073263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "073264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "074260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "074261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "074262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "075201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "075202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "076201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "076202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "076203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "077201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "077202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "077203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "077204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "078201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "078202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "078203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "078260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "078261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "079201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080203");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080204");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080205");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "080260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081260");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081261");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081262");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081263");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081264");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081265");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081266");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "081267");
        }
    }
}
