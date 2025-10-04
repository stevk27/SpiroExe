using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

class Program
{
    static void Main()
    {
        string appPath = @"C:\Spirometer(Pro)\spirometer.exe";
        string reportFolder = @"C:\Spirometer(Pro)\report";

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
        Console.WriteLine("Surveillance du dossier des rapports...");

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
            Console.WriteLine($"PDF détecté : {e.FullPath}");
            pdfDetected = true;
        };

        watcher.EnableRaisingEvents = true;

        // Boucle de surveillance
        while (!pdfDetected)
        {
            Thread.Sleep(1000);
        }

        // Dès qu’un PDF est généré → fermer le logiciel
        Console.WriteLine("Rapport détecté, fermeture du logiciel...");

        try
        {
            if (!spiroProcess.HasExited)
            {
                spiroProcess.Kill();
                spiroProcess.WaitForExit();
            }
            Console.WriteLine("Logiciel Spirometer arrêté proprement.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Erreur lors de l'arrêt : " + ex.Message);
        }

        watcher.Dispose();
        Console.WriteLine("Script terminé.");
    }
}
