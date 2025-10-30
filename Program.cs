using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        string appPath = @"C:\Spirometer(Pro)\spirometer.exe";
        string reportFolder = @"C:\Spirometer(Pro)\report";

        // 🔹 Demande du numéro de facture
        Console.Write("Entrez le numéro de la facture : ");
        string invoiceNumber = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(invoiceNumber))
        {
            Console.WriteLine("❌ Numéro de facture invalide !");
            return;
        }

        // 🔹 Construire l’URL de ton API Django
        string apiUrl = $"http://127.0.0.1:8000/api/invoice/number/?invoiceNumber={invoiceNumber}";

        Console.WriteLine(apiUrl);
        Console.WriteLine("\nVérification du statut de paiement en cours...");

        bool isPaid = await CheckInvoicePaymentAsync(apiUrl);

        Console.WriteLine( isPaid);
        
        if (!isPaid)
        {
            Console.WriteLine("❌ La facture n'est pas payée. Veuillez effectuer le paiement avant d'utiliser le logiciel.");
            return;
        }

        Console.WriteLine("✅ Facture payée. Lancement du logiciel...\n");

        // Vérifie si le dossier de rapport existe
        if (!Directory.Exists(reportFolder))
        {
            Console.WriteLine("Le dossier de rapport n'existe pas : " + reportFolder);
            return;
        }

        // Lancer le logiciel de spirométrie
        Process spiroProcess = new Process();
        spiroProcess.StartInfo.FileName = appPath;
        spiroProcess.Start();

        Console.WriteLine("Logiciel Spirometer lancé !");
        Console.WriteLine("Surveillance du dossier des rapports...\n");

        // Créer un observateur pour détecter les nouveaux fichiers PDF
        FileSystemWatcher watcher = new FileSystemWatcher
        {
            Path = reportFolder,
            Filter = "*.pdf",
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime
        };

        bool pdfDetected = false;

        watcher.Created += (sender, e) =>
        {
            Console.WriteLine($"📄 Nouveau rapport détecté : {e.FullPath}");
            pdfDetected = true;
        };

        watcher.EnableRaisingEvents = true;

        // Boucle de surveillance
        while (!pdfDetected)
        {
            Thread.Sleep(1000);
        }

        // Dès qu’un PDF est généré → fermer le logiciel
        Console.WriteLine("\nRapport détecté, fermeture du logiciel...");

        try
        {
            if (!spiroProcess.HasExited)
            {
                spiroProcess.Kill();
                spiroProcess.WaitForExit();
            }
            Console.WriteLine("✅ Logiciel Spirometer arrêté proprement.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Erreur lors de l'arrêt : " + ex.Message);
        }

        watcher.Dispose();
        Console.WriteLine("Script terminé.");
    }

    // 🔹 Vérifie le paiement auprès de ton API Django
    static async Task<bool> CheckInvoicePaymentAsync(string apiUrl)
    {
        try
        {
            using (HttpClient client = new HttpClient())
            {
                // Si ton API nécessite un token d'authentification :
                // client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "TON_TOKEN");

                HttpResponseMessage response = await client.GetAsync(apiUrl);
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();

                // Attendu : { "paid": true } ou { "paid": false }
                Console.WriteLine("Erreur lors de l'arrêt : " + content.Contains("paid"));
                return content.Contains("paid");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("⚠️ Erreur lors de la vérification du paiement : " + ex.Message);
            return false;
        }
    }
}
