; TBAG - TaskBar App Groups installer (Inno Setup 6).
; Build with: "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\TBAG.iss

#define MyAppName "TBAG"
#define MyAppFullName "TBAG - TaskBar App Groups"
#ifndef MyAppVersion
#define MyAppVersion "1.2.1"
#endif
#define MyAppPublisher "TBAG"
#define MyAppExeName "TBAG.exe"

[Setup]
AppId={{B6E9D1D4-6B0A-4A65-9C5A-7E9F3B7C2D11}
AppName={#MyAppFullName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist\installer
OutputBaseFilename=TBAG-Setup
SetupIconFile=..\Assets\TBAG.ico
WizardSmallImageFile=..\Assets\installer-small.png
WizardImageFile=
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppFullName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
RestartIfNeededByRun=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "dutch"; MessagesFile: "compiler:Languages\Dutch.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "swedish"; MessagesFile: "compiler:Languages\Swedish.isl"

[CustomMessages]
english.TaskStartup=Start TBAG automatically when Windows starts
english.GroupStartup=Startup:
english.TaskDesktop=Create a desktop shortcut
english.GroupDesktop=Additional shortcuts:
english.RunStart=Start TBAG
english.UninstallShortcut=Uninstall TBAG
english.AppComment=TBAG - TaskBar App Groups
english.Already1=TBAG is already installed.
english.Already2=Choose Uninstall to remove TBAG. Choose Reinstall to update or reinstall TBAG. Choose Cancel to close this installer.
english.BtnUninstall=Uninstall
english.BtnReinstall=Reinstall
english.BtnCancel=Cancel
english.AppLanguage=App language
english.AppLanguageDesc=Choose the language that TBAG uses. The Windows language is selected for you.
english.AppLangRecommended=recommended
english.ErrUninstallStart=Could not start the TBAG uninstaller.
english.ErrUninstallExit=The TBAG uninstaller did not finish (exit code %1).
english.DownloadRuntime=Downloading the .NET Desktop Runtime 10...
english.DownloadRuntimePct=Downloading the .NET Desktop Runtime 10... (%1%%)
english.InstallRuntime=Installing the .NET Desktop Runtime 10...
english.ErrRuntimeDownload1=TBAG needs the .NET Desktop Runtime 10 (x64). It is not installed, and the automatic download failed:
english.ErrRuntimeDownload2=Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this installer again.
english.ErrRuntimeCancelled1=TBAG needs the .NET Desktop Runtime 10 (x64). You cancelled the administrator prompt, so it was not installed.
english.ErrRuntimeCancelled2=Run this installer again and allow the prompt, or install the runtime from https://dotnet.microsoft.com/download/dotnet/10.0.
english.ErrRuntimeStart1=TBAG needs the .NET Desktop Runtime 10 (x64), but its installer could not be started (error %1).
english.ErrRuntimeStart2=Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this installer again.
english.ErrRuntimeInstall1=The .NET Desktop Runtime 10 installation failed (exit code %1).
english.ErrRuntimeInstall2=Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this installer again.
english.ErrRuntimeIncomplete1=The .NET Desktop Runtime 10 installation did not complete.
english.ErrRuntimeIncomplete2=Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this installer again.
dutch.TaskStartup=TBAG automatisch starten wanneer Windows start
dutch.GroupStartup=Opstarten:
dutch.TaskDesktop=Snelkoppeling op het bureaublad maken
dutch.GroupDesktop=Extra snelkoppelingen:
dutch.RunStart=TBAG starten
dutch.UninstallShortcut=TBAG verwijderen
dutch.AppComment=TBAG - taakbalk-appgroepen
dutch.Already1=TBAG is al geïnstalleerd.
dutch.Already2=Kies Verwijderen om TBAG te verwijderen. Kies Opnieuw installeren om TBAG bij te werken of opnieuw te installeren. Kies Annuleren om dit installatieprogramma te sluiten.
dutch.BtnUninstall=Verwijderen
dutch.BtnReinstall=Opnieuw installeren
dutch.BtnCancel=Annuleren
dutch.AppLanguage=App-taal
dutch.AppLanguageDesc=Kies de taal die TBAG gebruikt. De taal van Windows is al gekozen.
dutch.AppLangRecommended=aanbevolen
dutch.ErrUninstallStart=Kan het verwijderprogramma van TBAG niet starten.
dutch.ErrUninstallExit=Het verwijderprogramma van TBAG is niet voltooid (foutcode %1).
dutch.DownloadRuntime=.NET Desktop Runtime 10 wordt gedownload...
dutch.DownloadRuntimePct=.NET Desktop Runtime 10 wordt gedownload... (%1%%)
dutch.InstallRuntime=.NET Desktop Runtime 10 wordt geïnstalleerd...
dutch.ErrRuntimeDownload1=TBAG heeft .NET Desktop Runtime 10 (x64) nodig. Deze is niet geïnstalleerd en de automatische download is mislukt:
dutch.ErrRuntimeDownload2=Installeer deze via https://dotnet.microsoft.com/download/dotnet/10.0 en voer dit installatieprogramma opnieuw uit.
dutch.ErrRuntimeCancelled1=TBAG heeft .NET Desktop Runtime 10 (x64) nodig. Je hebt de beheerdersvraag geannuleerd, dus deze is niet geïnstalleerd.
dutch.ErrRuntimeCancelled2=Voer dit installatieprogramma opnieuw uit en sta de vraag toe, of installeer de runtime via https://dotnet.microsoft.com/download/dotnet/10.0.
dutch.ErrRuntimeStart1=TBAG heeft .NET Desktop Runtime 10 (x64) nodig, maar het installatieprogramma kon niet worden gestart (fout %1).
dutch.ErrRuntimeStart2=Installeer deze via https://dotnet.microsoft.com/download/dotnet/10.0 en voer dit installatieprogramma opnieuw uit.
dutch.ErrRuntimeInstall1=De installatie van .NET Desktop Runtime 10 is mislukt (foutcode %1).
dutch.ErrRuntimeInstall2=Installeer deze via https://dotnet.microsoft.com/download/dotnet/10.0 en voer dit installatieprogramma opnieuw uit.
dutch.ErrRuntimeIncomplete1=De installatie van .NET Desktop Runtime 10 is niet voltooid.
dutch.ErrRuntimeIncomplete2=Installeer deze via https://dotnet.microsoft.com/download/dotnet/10.0 en voer dit installatieprogramma opnieuw uit.
german.TaskStartup=TBAG automatisch beim Start von Windows starten
german.GroupStartup=Autostart:
german.TaskDesktop=Verknüpfung auf dem Desktop erstellen
german.GroupDesktop=Zusätzliche Verknüpfungen:
german.RunStart=TBAG starten
german.UninstallShortcut=TBAG deinstallieren
german.AppComment=TBAG - Taskbar-App-Gruppen
german.Already1=TBAG ist bereits installiert.
german.Already2=Wähle Deinstallieren, um TBAG zu entfernen. Wähle Neu installieren, um TBAG zu aktualisieren oder neu zu installieren. Wähle Abbrechen, um das Setup zu schließen.
german.BtnUninstall=Deinstallieren
german.BtnReinstall=Neu installieren
german.BtnCancel=Abbrechen
german.AppLanguage=App-Sprache
german.AppLanguageDesc=Wähle die Sprache, die TBAG verwendet. Die Windows-Sprache ist bereits ausgewählt.
german.AppLangRecommended=empfohlen
german.ErrUninstallStart=Das TBAG-Deinstallationsprogramm konnte nicht gestartet werden.
german.ErrUninstallExit=Das TBAG-Deinstallationsprogramm wurde nicht beendet (Exitcode %1).
german.DownloadRuntime=.NET Desktop Runtime 10 wird heruntergeladen...
german.DownloadRuntimePct=.NET Desktop Runtime 10 wird heruntergeladen... (%1%%)
german.InstallRuntime=.NET Desktop Runtime 10 wird installiert...
german.ErrRuntimeDownload1=TBAG benötigt .NET Desktop Runtime 10 (x64). Sie ist nicht installiert, und der automatische Download ist fehlgeschlagen:
german.ErrRuntimeDownload2=Installiere sie von https://dotnet.microsoft.com/download/dotnet/10.0 und starte das Setup erneut.
german.ErrRuntimeCancelled1=TBAG benötigt .NET Desktop Runtime 10 (x64). Sie haben die Administratorabfrage abgebrochen, daher wurde sie nicht installiert.
german.ErrRuntimeCancelled2=Starte das Setup erneut und erlaube die Abfrage, oder installiere die Runtime von https://dotnet.microsoft.com/download/dotnet/10.0.
german.ErrRuntimeStart1=TBAG benötigt .NET Desktop Runtime 10 (x64), aber das Installationsprogramm konnte nicht gestartet werden (Fehler %1).
german.ErrRuntimeStart2=Installiere sie von https://dotnet.microsoft.com/download/dotnet/10.0 und starte das Setup erneut.
german.ErrRuntimeInstall1=Die Installation von .NET Desktop Runtime 10 ist fehlgeschlagen (Exitcode %1).
german.ErrRuntimeInstall2=Installiere sie von https://dotnet.microsoft.com/download/dotnet/10.0 und starte das Setup erneut.
german.ErrRuntimeIncomplete1=Die Installation von .NET Desktop Runtime 10 wurde nicht abgeschlossen.
german.ErrRuntimeIncomplete2=Installiere sie von https://dotnet.microsoft.com/download/dotnet/10.0 und starte das Setup erneut.
french.TaskStartup=Lancer TBAG automatiquement au démarrage de Windows
french.GroupStartup=Démarrage :
french.TaskDesktop=Créer un raccourci sur le Bureau
french.GroupDesktop=Raccourcis supplémentaires :
french.RunStart=Lancer TBAG
french.UninstallShortcut=Désinstaller TBAG
french.AppComment=TBAG - groupes d'applications de la barre des tâches
french.Already1=TBAG est déjà installé.
french.Already2=Choisissez Désinstaller pour supprimer TBAG. Choisissez Réinstaller pour mettre à jour ou réinstaller TBAG. Choisissez Annuler pour fermer ce programme d'installation.
french.BtnUninstall=Désinstaller
french.BtnReinstall=Réinstaller
french.BtnCancel=Annuler
french.AppLanguage=Langue de l'application
french.AppLanguageDesc=Choisissez la langue utilisée par TBAG. La langue de Windows est déjà sélectionnée.
french.AppLangRecommended=recommandé
french.ErrUninstallStart=Impossible de démarrer le programme de désinstallation de TBAG.
french.ErrUninstallExit=Le programme de désinstallation de TBAG ne s'est pas terminé (code %1).
french.DownloadRuntime=Téléchargement de .NET Desktop Runtime 10...
french.DownloadRuntimePct=Téléchargement de .NET Desktop Runtime 10... (%1%%)
french.InstallRuntime=Installation de .NET Desktop Runtime 10...
french.ErrRuntimeDownload1=TBAG a besoin de .NET Desktop Runtime 10 (x64). Il n'est pas installé et le téléchargement automatique a échoué :
french.ErrRuntimeDownload2=Installez-le depuis https://dotnet.microsoft.com/download/dotnet/10.0 et relancez ce programme d'installation.
french.ErrRuntimeCancelled1=TBAG a besoin de .NET Desktop Runtime 10 (x64). Vous avez annulé la demande d'administrateur, il n'a donc pas été installé.
french.ErrRuntimeCancelled2=Relancez ce programme d'installation et acceptez la demande, ou installez le runtime depuis https://dotnet.microsoft.com/download/dotnet/10.0.
french.ErrRuntimeStart1=TBAG a besoin de .NET Desktop Runtime 10 (x64), mais son programme d'installation n'a pas pu être démarré (erreur %1).
french.ErrRuntimeStart2=Installez-le depuis https://dotnet.microsoft.com/download/dotnet/10.0 et relancez ce programme d'installation.
french.ErrRuntimeInstall1=L'installation de .NET Desktop Runtime 10 a échoué (code %1).
french.ErrRuntimeInstall2=Installez-le depuis https://dotnet.microsoft.com/download/dotnet/10.0 et relancez ce programme d'installation.
french.ErrRuntimeIncomplete1=L'installation de .NET Desktop Runtime 10 ne s'est pas terminée.
french.ErrRuntimeIncomplete2=Installez-le depuis https://dotnet.microsoft.com/download/dotnet/10.0 et relancez ce programme d'installation.
spanish.TaskStartup=Iniciar TBAG automáticamente al arrancar Windows
spanish.GroupStartup=Inicio:
spanish.TaskDesktop=Crear un acceso directo en el escritorio
spanish.GroupDesktop=Accesos directos adicionales:
spanish.RunStart=Iniciar TBAG
spanish.UninstallShortcut=Desinstalar TBAG
spanish.AppComment=TBAG - grupos de aplicaciones de la barra de tareas
spanish.Already1=TBAG ya está instalado.
spanish.Already2=Elige Desinstalar para quitar TBAG. Elige Reinstalar para actualizar o reinstalar TBAG. Elige Cancelar para cerrar este instalador.
spanish.BtnUninstall=Desinstalar
spanish.BtnReinstall=Reinstalar
spanish.BtnCancel=Cancelar
spanish.AppLanguage=Idioma de la aplicación
spanish.AppLanguageDesc=Elige el idioma que usa TBAG. El idioma de Windows ya está seleccionado.
spanish.AppLangRecommended=recomendado
spanish.ErrUninstallStart=No se pudo iniciar el desinstalador de TBAG.
spanish.ErrUninstallExit=El desinstalador de TBAG no terminó (código de salida %1).
spanish.DownloadRuntime=Descargando .NET Desktop Runtime 10...
spanish.DownloadRuntimePct=Descargando .NET Desktop Runtime 10... (%1%%)
spanish.InstallRuntime=Instalando .NET Desktop Runtime 10...
spanish.ErrRuntimeDownload1=TBAG necesita .NET Desktop Runtime 10 (x64). No está instalado y la descarga automática falló:
spanish.ErrRuntimeDownload2=Instálalo desde https://dotnet.microsoft.com/download/dotnet/10.0 y vuelve a ejecutar este instalador.
spanish.ErrRuntimeCancelled1=TBAG necesita .NET Desktop Runtime 10 (x64). Cancelaste la petición de administrador, así que no se instaló.
spanish.ErrRuntimeCancelled2=Vuelve a ejecutar este instalador y permite la petición, o instala el runtime desde https://dotnet.microsoft.com/download/dotnet/10.0.
spanish.ErrRuntimeStart1=TBAG necesita .NET Desktop Runtime 10 (x64), pero no se pudo iniciar su instalador (error %1).
spanish.ErrRuntimeStart2=Instálalo desde https://dotnet.microsoft.com/download/dotnet/10.0 y vuelve a ejecutar este instalador.
spanish.ErrRuntimeInstall1=La instalación de .NET Desktop Runtime 10 falló (código de salida %1).
spanish.ErrRuntimeInstall2=Instálalo desde https://dotnet.microsoft.com/download/dotnet/10.0 y vuelve a ejecutar este instalador.
spanish.ErrRuntimeIncomplete1=La instalación de .NET Desktop Runtime 10 no se completó.
spanish.ErrRuntimeIncomplete2=Instálalo desde https://dotnet.microsoft.com/download/dotnet/10.0 y vuelve a ejecutar este instalador.
italian.TaskStartup=Avvia TBAG automaticamente all'avvio di Windows
italian.GroupStartup=Avvio:
italian.TaskDesktop=Crea un collegamento sul desktop
italian.GroupDesktop=Collegamenti aggiuntivi:
italian.RunStart=Avvia TBAG
italian.UninstallShortcut=Disinstalla TBAG
italian.AppComment=TBAG - gruppi di app della barra delle applicazioni
italian.Already1=TBAG è già installato.
italian.Already2=Scegli Disinstalla per rimuovere TBAG. Scegli Reinstalla per aggiornare o reinstallare TBAG. Scegli Annulla per chiudere questo programma di installazione.
italian.BtnUninstall=Disinstalla
italian.BtnReinstall=Reinstalla
italian.BtnCancel=Annulla
italian.AppLanguage=Lingua dell'app
italian.AppLanguageDesc=Scegli la lingua usata da TBAG. La lingua di Windows è già selezionata.
italian.AppLangRecommended=consigliato
italian.ErrUninstallStart=Impossibile avviare il disinstallatore di TBAG.
italian.ErrUninstallExit=Il disinstallatore di TBAG non è terminato (codice %1).
italian.DownloadRuntime=Download di .NET Desktop Runtime 10...
italian.DownloadRuntimePct=Download di .NET Desktop Runtime 10... (%1%%)
italian.InstallRuntime=Installazione di .NET Desktop Runtime 10...
italian.ErrRuntimeDownload1=TBAG richiede .NET Desktop Runtime 10 (x64). Non è installato e il download automatico non è riuscito:
italian.ErrRuntimeDownload2=Installalo da https://dotnet.microsoft.com/download/dotnet/10.0 e riesegui questo programma di installazione.
italian.ErrRuntimeCancelled1=TBAG richiede .NET Desktop Runtime 10 (x64). Hai annullato la richiesta di amministratore, quindi non è stato installato.
italian.ErrRuntimeCancelled2=Riesegui questo programma di installazione e consenti la richiesta, oppure installa il runtime da https://dotnet.microsoft.com/download/dotnet/10.0.
italian.ErrRuntimeStart1=TBAG richiede .NET Desktop Runtime 10 (x64), ma non è stato possibile avviare il suo programma di installazione (errore %1).
italian.ErrRuntimeStart2=Installalo da https://dotnet.microsoft.com/download/dotnet/10.0 e riesegui questo programma di installazione.
italian.ErrRuntimeInstall1=L'installazione di .NET Desktop Runtime 10 non è riuscita (codice %1).
italian.ErrRuntimeInstall2=Installalo da https://dotnet.microsoft.com/download/dotnet/10.0 e riesegui questo programma di installazione.
italian.ErrRuntimeIncomplete1=L'installazione di .NET Desktop Runtime 10 non è stata completata.
italian.ErrRuntimeIncomplete2=Installalo da https://dotnet.microsoft.com/download/dotnet/10.0 e riesegui questo programma di installazione.
brazilianportuguese.TaskStartup=Iniciar o TBAG automaticamente quando o Windows iniciar
brazilianportuguese.GroupStartup=Inicialização:
brazilianportuguese.TaskDesktop=Criar um atalho na área de trabalho
brazilianportuguese.GroupDesktop=Atalhos adicionais:
brazilianportuguese.RunStart=Iniciar o TBAG
brazilianportuguese.UninstallShortcut=Desinstalar o TBAG
brazilianportuguese.AppComment=TBAG - grupos de aplicativos da barra de tarefas
brazilianportuguese.Already1=O TBAG já está instalado.
brazilianportuguese.Already2=Escolha Desinstalar para remover o TBAG. Escolha Reinstalar para atualizar ou reinstalar o TBAG. Escolha Cancelar para fechar este instalador.
brazilianportuguese.BtnUninstall=Desinstalar
brazilianportuguese.BtnReinstall=Reinstalar
brazilianportuguese.BtnCancel=Cancelar
brazilianportuguese.AppLanguage=Idioma do app
brazilianportuguese.AppLanguageDesc=Escolha o idioma que o TBAG usa. O idioma do Windows já está selecionado.
brazilianportuguese.AppLangRecommended=recomendado
brazilianportuguese.ErrUninstallStart=Não foi possível iniciar o desinstalador do TBAG.
brazilianportuguese.ErrUninstallExit=O desinstalador do TBAG não terminou (código %1).
brazilianportuguese.DownloadRuntime=Baixando o .NET Desktop Runtime 10...
brazilianportuguese.DownloadRuntimePct=Baixando o .NET Desktop Runtime 10... (%1%%)
brazilianportuguese.InstallRuntime=Instalando o .NET Desktop Runtime 10...
brazilianportuguese.ErrRuntimeDownload1=O TBAG precisa do .NET Desktop Runtime 10 (x64). Ele não está instalado e o download automático falhou:
brazilianportuguese.ErrRuntimeDownload2=Instale-o em https://dotnet.microsoft.com/download/dotnet/10.0 e execute este instalador novamente.
brazilianportuguese.ErrRuntimeCancelled1=O TBAG precisa do .NET Desktop Runtime 10 (x64). Você cancelou o pedido de administrador, então ele não foi instalado.
brazilianportuguese.ErrRuntimeCancelled2=Execute este instalador novamente e permita o pedido, ou instale o runtime em https://dotnet.microsoft.com/download/dotnet/10.0.
brazilianportuguese.ErrRuntimeStart1=O TBAG precisa do .NET Desktop Runtime 10 (x64), mas o instalador dele não pôde ser iniciado (erro %1).
brazilianportuguese.ErrRuntimeStart2=Instale-o em https://dotnet.microsoft.com/download/dotnet/10.0 e execute este instalador novamente.
brazilianportuguese.ErrRuntimeInstall1=A instalação do .NET Desktop Runtime 10 falhou (código %1).
brazilianportuguese.ErrRuntimeInstall2=Instale-o em https://dotnet.microsoft.com/download/dotnet/10.0 e execute este instalador novamente.
brazilianportuguese.ErrRuntimeIncomplete1=A instalação do .NET Desktop Runtime 10 não foi concluída.
brazilianportuguese.ErrRuntimeIncomplete2=Instale-o em https://dotnet.microsoft.com/download/dotnet/10.0 e execute este instalador novamente.
polish.TaskStartup=Uruchamiaj TBAG automatycznie przy starcie Windows
polish.GroupStartup=Autostart:
polish.TaskDesktop=Utwórz skrót na pulpicie
polish.GroupDesktop=Dodatkowe skróty:
polish.RunStart=Uruchom TBAG
polish.UninstallShortcut=Odinstaluj TBAG
polish.AppComment=TBAG - grupy aplikacji na pasku zadań
polish.Already1=TBAG jest już zainstalowany.
polish.Already2=Wybierz Odinstaluj, aby usunąć TBAG. Wybierz Zainstaluj ponownie, aby zaktualizować lub ponownie zainstalować TBAG. Wybierz Anuluj, aby zamknąć instalator.
polish.BtnUninstall=Odinstaluj
polish.BtnReinstall=Zainstaluj ponownie
polish.BtnCancel=Anuluj
polish.AppLanguage=Język aplikacji
polish.AppLanguageDesc=Wybierz język używany przez TBAG. Język Windows jest już wybrany.
polish.AppLangRecommended=zalecany
polish.ErrUninstallStart=Nie można uruchomić deinstalatora TBAG.
polish.ErrUninstallExit=Deinstalator TBAG nie zakończył pracy (kod %1).
polish.DownloadRuntime=Pobieranie .NET Desktop Runtime 10...
polish.DownloadRuntimePct=Pobieranie .NET Desktop Runtime 10... (%1%%)
polish.InstallRuntime=Instalowanie .NET Desktop Runtime 10...
polish.ErrRuntimeDownload1=TBAG wymaga .NET Desktop Runtime 10 (x64). Nie jest zainstalowany, a automatyczne pobieranie nie powiodło się:
polish.ErrRuntimeDownload2=Zainstaluj go z https://dotnet.microsoft.com/download/dotnet/10.0 i uruchom instalator ponownie.
polish.ErrRuntimeCancelled1=TBAG wymaga .NET Desktop Runtime 10 (x64). Anulowano prośbę o uprawnienia administratora, więc nie został zainstalowany.
polish.ErrRuntimeCancelled2=Uruchom instalator ponownie i zezwól na prośbę lub zainstaluj środowisko z https://dotnet.microsoft.com/download/dotnet/10.0.
polish.ErrRuntimeStart1=TBAG wymaga .NET Desktop Runtime 10 (x64), ale nie można uruchomić jego instalatora (błąd %1).
polish.ErrRuntimeStart2=Zainstaluj go z https://dotnet.microsoft.com/download/dotnet/10.0 i uruchom instalator ponownie.
polish.ErrRuntimeInstall1=Instalacja .NET Desktop Runtime 10 nie powiodła się (kod %1).
polish.ErrRuntimeInstall2=Zainstaluj go z https://dotnet.microsoft.com/download/dotnet/10.0 i uruchom instalator ponownie.
polish.ErrRuntimeIncomplete1=Instalacja .NET Desktop Runtime 10 nie została ukończona.
polish.ErrRuntimeIncomplete2=Zainstaluj go z https://dotnet.microsoft.com/download/dotnet/10.0 i uruchom instalator ponownie.
russian.TaskStartup=Запускать TBAG автоматически при запуске Windows
russian.GroupStartup=Автозапуск:
russian.TaskDesktop=Создать ярлык на рабочем столе
russian.GroupDesktop=Дополнительные ярлыки:
russian.RunStart=Запустить TBAG
russian.UninstallShortcut=Удалить TBAG
russian.AppComment=TBAG - группы приложений на панели задач
russian.Already1=TBAG уже установлен.
russian.Already2=Выберите «Удалить», чтобы удалить TBAG. Выберите «Переустановить», чтобы обновить или переустановить TBAG. Выберите «Отмена», чтобы закрыть установщик.
russian.BtnUninstall=Удалить
russian.BtnReinstall=Переустановить
russian.BtnCancel=Отмена
russian.AppLanguage=Язык приложения
russian.AppLanguageDesc=Выберите язык, который использует TBAG. Язык Windows уже выбран.
russian.AppLangRecommended=рекомендуется
russian.ErrUninstallStart=Не удалось запустить деинсталлятор TBAG.
russian.ErrUninstallExit=Деинсталлятор TBAG не завершился (код %1).
russian.DownloadRuntime=Загрузка .NET Desktop Runtime 10...
russian.DownloadRuntimePct=Загрузка .NET Desktop Runtime 10... (%1%%)
russian.InstallRuntime=Установка .NET Desktop Runtime 10...
russian.ErrRuntimeDownload1=Для TBAG требуется .NET Desktop Runtime 10 (x64). Он не установлен, а автоматическая загрузка не удалась:
russian.ErrRuntimeDownload2=Установите его с https://dotnet.microsoft.com/download/dotnet/10.0 и снова запустите установщик.
russian.ErrRuntimeCancelled1=Для TBAG требуется .NET Desktop Runtime 10 (x64). Вы отменили запрос прав администратора, поэтому он не установлен.
russian.ErrRuntimeCancelled2=Снова запустите установщик и разрешите запрос или установите среду с https://dotnet.microsoft.com/download/dotnet/10.0.
russian.ErrRuntimeStart1=Для TBAG требуется .NET Desktop Runtime 10 (x64), но его установщик не удалось запустить (ошибка %1).
russian.ErrRuntimeStart2=Установите его с https://dotnet.microsoft.com/download/dotnet/10.0 и снова запустите установщик.
russian.ErrRuntimeInstall1=Установка .NET Desktop Runtime 10 не удалась (код %1).
russian.ErrRuntimeInstall2=Установите его с https://dotnet.microsoft.com/download/dotnet/10.0 и снова запустите установщик.
russian.ErrRuntimeIncomplete1=Установка .NET Desktop Runtime 10 не завершена.
russian.ErrRuntimeIncomplete2=Установите его с https://dotnet.microsoft.com/download/dotnet/10.0 и снова запустите установщик.
japanese.TaskStartup=Windows の起動時に TBAG を自動的に開始
japanese.GroupStartup=スタートアップ:
japanese.TaskDesktop=デスクトップにショートカットを作成
japanese.GroupDesktop=追加のショートカット:
japanese.RunStart=TBAG を開始
japanese.UninstallShortcut=TBAG をアンインストール
japanese.AppComment=TBAG - タスクバー アプリ グループ
japanese.Already1=TBAG はすでにインストールされています。
japanese.Already2=TBAG を削除するには [アンインストール] を選びます。更新または再インストールするには [再インストール] を選びます。セットアップを閉じるには [キャンセル] を選びます。
japanese.BtnUninstall=アンインストール
japanese.BtnReinstall=再インストール
japanese.BtnCancel=キャンセル
japanese.AppLanguage=アプリの言語
japanese.AppLanguageDesc=TBAG が使う言語を選びます。Windows の言語がすでに選ばれています。
japanese.AppLangRecommended=推奨
japanese.ErrUninstallStart=TBAG のアンインストーラーを開始できませんでした。
japanese.ErrUninstallExit=TBAG のアンインストーラーが完了しませんでした (終了コード %1)。
japanese.DownloadRuntime=.NET Desktop Runtime 10 をダウンロードしています...
japanese.DownloadRuntimePct=.NET Desktop Runtime 10 をダウンロードしています... (%1%%)
japanese.InstallRuntime=.NET Desktop Runtime 10 をインストールしています...
japanese.ErrRuntimeDownload1=TBAG には .NET Desktop Runtime 10 (x64) が必要です。インストールされておらず、自動ダウンロードに失敗しました:
japanese.ErrRuntimeDownload2=https://dotnet.microsoft.com/download/dotnet/10.0 からインストールし、このセットアップを再実行してください。
japanese.ErrRuntimeCancelled1=TBAG には .NET Desktop Runtime 10 (x64) が必要です。管理者の確認をキャンセルしたため、インストールされませんでした。
japanese.ErrRuntimeCancelled2=このセットアップを再実行して確認を許可するか、https://dotnet.microsoft.com/download/dotnet/10.0 からランタイムをインストールしてください。
japanese.ErrRuntimeStart1=TBAG には .NET Desktop Runtime 10 (x64) が必要ですが、そのインストーラーを開始できませんでした (エラー %1)。
japanese.ErrRuntimeStart2=https://dotnet.microsoft.com/download/dotnet/10.0 からインストールし、このセットアップを再実行してください。
japanese.ErrRuntimeInstall1=.NET Desktop Runtime 10 のインストールに失敗しました (終了コード %1)。
japanese.ErrRuntimeInstall2=https://dotnet.microsoft.com/download/dotnet/10.0 からインストールし、このセットアップを再実行してください。
japanese.ErrRuntimeIncomplete1=.NET Desktop Runtime 10 のインストールが完了しませんでした。
japanese.ErrRuntimeIncomplete2=https://dotnet.microsoft.com/download/dotnet/10.0 からインストールし、このセットアップを再実行してください。
korean.TaskStartup=Windows 시작 시 TBAG 자동으로 시작
korean.GroupStartup=시작 프로그램:
korean.TaskDesktop=바탕 화면에 바로 가기 만들기
korean.GroupDesktop=추가 바로 가기:
korean.RunStart=TBAG 시작
korean.UninstallShortcut=TBAG 제거
korean.AppComment=TBAG - 작업 표시줄 앱 그룹
korean.Already1=TBAG이(가) 이미 설치되어 있습니다.
korean.Already2=TBAG을(를) 제거하려면 제거를 선택합니다. 업데이트하거나 다시 설치하려면 다시 설치를 선택합니다. 설치 프로그램을 닫으려면 취소를 선택합니다.
korean.BtnUninstall=제거
korean.BtnReinstall=다시 설치
korean.BtnCancel=취소
korean.AppLanguage=앱 언어
korean.AppLanguageDesc=TBAG에서 사용할 언어를 선택합니다. Windows 언어가 이미 선택되어 있습니다.
korean.AppLangRecommended=권장
korean.ErrUninstallStart=TBAG 제거 프로그램을 시작할 수 없습니다.
korean.ErrUninstallExit=TBAG 제거 프로그램이 완료되지 않았습니다 (종료 코드 %1).
korean.DownloadRuntime=.NET Desktop Runtime 10 다운로드 중...
korean.DownloadRuntimePct=.NET Desktop Runtime 10 다운로드 중... (%1%%)
korean.InstallRuntime=.NET Desktop Runtime 10 설치 중...
korean.ErrRuntimeDownload1=TBAG에는 .NET Desktop Runtime 10 (x64)이(가) 필요합니다. 설치되어 있지 않고 자동 다운로드에 실패했습니다:
korean.ErrRuntimeDownload2=https://dotnet.microsoft.com/download/dotnet/10.0에서 설치한 후 이 설치 프로그램을 다시 실행하세요.
korean.ErrRuntimeCancelled1=TBAG에는 .NET Desktop Runtime 10 (x64)이(가) 필요합니다. 관리자 요청을 취소했기 때문에 설치되지 않았습니다.
korean.ErrRuntimeCancelled2=이 설치 프로그램을 다시 실행하고 요청을 허용하거나 https://dotnet.microsoft.com/download/dotnet/10.0에서 런타임을 설치하세요.
korean.ErrRuntimeStart1=TBAG에는 .NET Desktop Runtime 10 (x64)이(가) 필요하지만 설치 프로그램을 시작할 수 없습니다 (오류 %1).
korean.ErrRuntimeStart2=https://dotnet.microsoft.com/download/dotnet/10.0에서 설치한 후 이 설치 프로그램을 다시 실행하세요.
korean.ErrRuntimeInstall1=.NET Desktop Runtime 10 설치에 실패했습니다 (종료 코드 %1).
korean.ErrRuntimeInstall2=https://dotnet.microsoft.com/download/dotnet/10.0에서 설치한 후 이 설치 프로그램을 다시 실행하세요.
korean.ErrRuntimeIncomplete1=.NET Desktop Runtime 10 설치가 완료되지 않았습니다.
korean.ErrRuntimeIncomplete2=https://dotnet.microsoft.com/download/dotnet/10.0에서 설치한 후 이 설치 프로그램을 다시 실행하세요.
turkish.TaskStartup=TBAG'i Windows başladığında otomatik olarak başlat
turkish.GroupStartup=Başlangıç:
turkish.TaskDesktop=Masaüstü kısayolu oluştur
turkish.GroupDesktop=Ek kısayollar:
turkish.RunStart=TBAG'i başlat
turkish.UninstallShortcut=TBAG'i kaldır
turkish.AppComment=TBAG - görev çubuğu uygulama grupları
turkish.Already1=TBAG zaten yüklü.
turkish.Already2=TBAG'i kaldırmak için Kaldır'ı seçin. Güncellemek veya yeniden yüklemek için Yeniden yükle'yi seçin. Bu kurulumu kapatmak için İptal'i seçin.
turkish.BtnUninstall=Kaldır
turkish.BtnReinstall=Yeniden yükle
turkish.BtnCancel=İptal
turkish.AppLanguage=Uygulama dili
turkish.AppLanguageDesc=TBAG'ın kullanacağı dili seçin. Windows dili zaten seçili.
turkish.AppLangRecommended=önerilen
turkish.ErrUninstallStart=TBAG kaldırıcısı başlatılamadı.
turkish.ErrUninstallExit=TBAG kaldırıcısı tamamlanmadı (çıkış kodu %1).
turkish.DownloadRuntime=.NET Desktop Runtime 10 indiriliyor...
turkish.DownloadRuntimePct=.NET Desktop Runtime 10 indiriliyor... (%1%%)
turkish.InstallRuntime=.NET Desktop Runtime 10 yükleniyor...
turkish.ErrRuntimeDownload1=TBAG için .NET Desktop Runtime 10 (x64) gerekir. Yüklü değil ve otomatik indirme başarısız oldu:
turkish.ErrRuntimeDownload2=https://dotnet.microsoft.com/download/dotnet/10.0 adresinden yükleyin ve bu kurulumu yeniden çalıştırın.
turkish.ErrRuntimeCancelled1=TBAG için .NET Desktop Runtime 10 (x64) gerekir. Yönetici isteğini iptal ettiniz, bu yüzden yüklenmedi.
turkish.ErrRuntimeCancelled2=Bu kurulumu yeniden çalıştırıp isteğe izin verin veya çalışma zamanını https://dotnet.microsoft.com/download/dotnet/10.0 adresinden yükleyin.
turkish.ErrRuntimeStart1=TBAG için .NET Desktop Runtime 10 (x64) gerekir, ancak yükleyicisi başlatılamadı (hata %1).
turkish.ErrRuntimeStart2=https://dotnet.microsoft.com/download/dotnet/10.0 adresinden yükleyin ve bu kurulumu yeniden çalıştırın.
turkish.ErrRuntimeInstall1=.NET Desktop Runtime 10 yüklemesi başarısız oldu (çıkış kodu %1).
turkish.ErrRuntimeInstall2=https://dotnet.microsoft.com/download/dotnet/10.0 adresinden yükleyin ve bu kurulumu yeniden çalıştırın.
turkish.ErrRuntimeIncomplete1=.NET Desktop Runtime 10 yüklemesi tamamlanmadı.
turkish.ErrRuntimeIncomplete2=https://dotnet.microsoft.com/download/dotnet/10.0 adresinden yükleyin ve bu kurulumu yeniden çalıştırın.
swedish.TaskStartup=Starta TBAG automatiskt när Windows startar
swedish.GroupStartup=Start:
swedish.TaskDesktop=Skapa en skrivbordsgenväg
swedish.GroupDesktop=Ytterligare genvägar:
swedish.RunStart=Starta TBAG
swedish.UninstallShortcut=Avinstallera TBAG
swedish.AppComment=TBAG - appgrupper i aktivitetsfältet
swedish.Already1=TBAG är redan installerat.
swedish.Already2=Välj Avinstallera för att ta bort TBAG. Välj Installera om för att uppdatera eller installera om TBAG. Välj Avbryt för att stänga installationsprogrammet.
swedish.BtnUninstall=Avinstallera
swedish.BtnReinstall=Installera om
swedish.BtnCancel=Avbryt
swedish.AppLanguage=Appens språk
swedish.AppLanguageDesc=Välj språket som TBAG använder. Windows språk är redan valt.
swedish.AppLangRecommended=rekommenderad
swedish.ErrUninstallStart=Kunde inte starta TBAG:s avinstallationsprogram.
swedish.ErrUninstallExit=TBAG:s avinstallationsprogram avslutades inte (felkod %1).
swedish.DownloadRuntime=Laddar ner .NET Desktop Runtime 10...
swedish.DownloadRuntimePct=Laddar ner .NET Desktop Runtime 10... (%1%%)
swedish.InstallRuntime=Installerar .NET Desktop Runtime 10...
swedish.ErrRuntimeDownload1=TBAG behöver .NET Desktop Runtime 10 (x64). Den är inte installerad och den automatiska nedladdningen misslyckades:
swedish.ErrRuntimeDownload2=Installera den från https://dotnet.microsoft.com/download/dotnet/10.0 och kör installationsprogrammet igen.
swedish.ErrRuntimeCancelled1=TBAG behöver .NET Desktop Runtime 10 (x64). Du avbröt administratörsfrågan, så den installerades inte.
swedish.ErrRuntimeCancelled2=Kör installationsprogrammet igen och tillåt frågan, eller installera körmiljön från https://dotnet.microsoft.com/download/dotnet/10.0.
swedish.ErrRuntimeStart1=TBAG behöver .NET Desktop Runtime 10 (x64), men installationsprogrammet kunde inte startas (fel %1).
swedish.ErrRuntimeStart2=Installera den från https://dotnet.microsoft.com/download/dotnet/10.0 och kör installationsprogrammet igen.
swedish.ErrRuntimeInstall1=Installationen av .NET Desktop Runtime 10 misslyckades (felkod %1).
swedish.ErrRuntimeInstall2=Installera den från https://dotnet.microsoft.com/download/dotnet/10.0 och kör installationsprogrammet igen.
swedish.ErrRuntimeIncomplete1=Installationen av .NET Desktop Runtime 10 slutfördes inte.
swedish.ErrRuntimeIncomplete2=Installera den från https://dotnet.microsoft.com/download/dotnet/10.0 och kör installationsprogrammet igen.

[Tasks]
Name: "startup"; Description: "{cm:TaskStartup}"; GroupDescription: "{cm:GroupStartup}"
Name: "desktopicon"; Description: "{cm:TaskDesktop}"; GroupDescription: "{cm:GroupDesktop}"; Flags: unchecked

[Files]
Source: "..\dist\TBAG\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{commonprograms}\{#MyAppName}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "{cm:AppComment}"
Name: "{commonprograms}\{#MyAppName}\{cm:UninstallShortcut}"; Filename: "{uninstallexe}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "TBAG"; ValueData: """{app}\{#MyAppExeName}"" --startup"; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:RunStart}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#MyAppExeName}"; Parameters: "--startup"; Flags: nowait runhidden; Check: IsUpdateStart

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im {#MyAppExeName}"; Flags: runhidden; RunOnceId: "StopTBAG"

[Code]
const
  DotNetDownloadUrl = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe';
  DotNetRuntimeFile = 'windowsdesktop-runtime-10-win-x64.exe';

function GetExistingUninstaller: String;
var
  UninstallString: String;
begin
  Result := '';
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B6E9D1D4-6B0A-4A65-9C5A-7E9F3B7C2D11}_is1', 'UninstallString', UninstallString)
     or RegQueryStringValue(HKLM, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B6E9D1D4-6B0A-4A65-9C5A-7E9F3B7C2D11}_is1', 'UninstallString', UninstallString) then
  begin
    UninstallString := RemoveQuotes(UninstallString);
    if FileExists(UninstallString) then
      Result := UninstallString;
  end;
end;

function CM(const Name: String): String;
begin
  Result := ExpandConstant('{cm:' + Name + '}');
end;

function CM1(const Name, Arg: String): String;
var
  S: String;
  P: Integer;
begin
  S := ExpandConstant('{cm:' + Name + '}');
  P := Pos('%1', S);
  if P > 0 then
    S := Copy(S, 1, P - 1) + Arg + Copy(S, P + 2, Length(S));
  Result := S;
end;

function AskAlreadyInstalled: Integer;
var
  Form: TSetupForm;
  Text: TNewStaticText;
  UninstallBtn, ReinstallBtn, CancelBtn: TNewButton;
  W, X: Integer;
  UCap, RCap, CCap: String;
begin
  Form := CreateCustomForm(ScaleX(520), ScaleY(190), False, True);
  try
    Form.Caption := 'TBAG';

    Text := TNewStaticText.Create(Form);
    Text.Parent := Form;
    Text.Left := ScaleX(22);
    Text.Top := ScaleY(20);
    Text.Width := Form.ClientWidth - ScaleX(44);
    Text.Height := ScaleY(90);
    Text.AutoSize := False;
    Text.WordWrap := True;
    Text.Caption := CM('Already1') + #13#10#13#10 + CM('Already2');

    UCap := CM('BtnUninstall');
    RCap := CM('BtnReinstall');
    CCap := CM('BtnCancel');
    W := Form.CalculateButtonWidth([UCap, RCap, CCap]);
    X := (Form.ClientWidth - (3 * W + ScaleX(16))) div 2;

    UninstallBtn := TNewButton.Create(Form);
    UninstallBtn.Parent := Form;
    UninstallBtn.Caption := UCap;
    UninstallBtn.ModalResult := mrYes;
    UninstallBtn.Left := X;
    UninstallBtn.Top := Form.ClientHeight - ScaleY(23 + 14);
    UninstallBtn.Width := W;
    UninstallBtn.Height := ScaleY(23);

    ReinstallBtn := TNewButton.Create(Form);
    ReinstallBtn.Parent := Form;
    ReinstallBtn.Caption := RCap;
    ReinstallBtn.ModalResult := mrNo;
    ReinstallBtn.Default := True;
    ReinstallBtn.Left := X + W + ScaleX(8);
    ReinstallBtn.Top := Form.ClientHeight - ScaleY(23 + 14);
    ReinstallBtn.Width := W;
    ReinstallBtn.Height := ScaleY(23);

    CancelBtn := TNewButton.Create(Form);
    CancelBtn.Parent := Form;
    CancelBtn.Caption := CCap;
    CancelBtn.ModalResult := mrCancel;
    CancelBtn.Left := X + 2 * W + ScaleX(16);
    CancelBtn.Top := Form.ClientHeight - ScaleY(23 + 14);
    CancelBtn.Width := W;
    CancelBtn.Height := ScaleY(23);

    Result := Form.ShowModal();
  finally
    Form.Free();
  end;
end;

function InitializeSetup(): Boolean;
var
  Uninstaller: String;
  ResultCode: Integer;
  Choice: Integer;
begin
  Result := True;
  Uninstaller := GetExistingUninstaller;
  if (Uninstaller = '') or WizardSilent then Exit;

  Choice := AskAlreadyInstalled;
  if Choice = mrYes then
  begin
    if not Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      MsgBox(CM('ErrUninstallStart'), mbError, MB_OK)
    else if (ResultCode <> 0) and (ResultCode <> 3010) and (ResultCode <> 1641) then
      MsgBox(CM1('ErrUninstallExit', IntToStr(ResultCode)), mbError, MB_OK);
    Result := False;
  end
  else if Choice = mrCancel then
    Result := False;
end;

function IsUpdateStart: Boolean;
begin
  Result := ExpandConstant('{param:AUTOSTART|0}') = '1';
end;

function IsDotNetDesktop10Installed: Boolean;
var
  FindRec: TFindRec;
  Root: String;
begin
  Result := False;
  Root := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App');
  if FindFirst(Root + '\10.*', FindRec) then
  try
    repeat
      if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then
      begin
        Result := True;
        Exit;
      end;
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

function OnRuntimeDownloadProgress(const Url, Filename: String; const Progress, ProgressMax: Int64): Boolean;
begin
  if ProgressMax > 0 then
    WizardForm.StatusLabel.Caption := CM1('DownloadRuntimePct', IntToStr(Progress * 100 div ProgressMax))
  else
    WizardForm.StatusLabel.Caption := CM('DownloadRuntime');
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
  RuntimePath: String;
begin
  Result := '';

  { Stop a running TBAG so the installer can replace its files. }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  { TBAG is published without the .NET runtime. Install the .NET Desktop Runtime 10 first
    if Windows does not have it yet. This needs internet access and an administrator prompt. }
  if not IsDotNetDesktop10Installed then
  begin
    WizardForm.StatusLabel.Caption := CM('DownloadRuntime');
    WizardForm.FilenameLabel.Caption := '';
    try
      DownloadTemporaryFile(DotNetDownloadUrl, DotNetRuntimeFile, '', @OnRuntimeDownloadProgress);
    except
      Result := CM('ErrRuntimeDownload1') + #13#10 +
        GetExceptionMessage + #13#10#13#10 +
        CM('ErrRuntimeDownload2');
      Exit;
    end;

    RuntimePath := ExpandConstant('{tmp}\' + DotNetRuntimeFile);
    WizardForm.StatusLabel.Caption := CM('InstallRuntime');
    if not ShellExec('runas', RuntimePath, '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    begin
      if ResultCode = 1223 then
        Result := CM('ErrRuntimeCancelled1') + #13#10#13#10 + CM('ErrRuntimeCancelled2')
      else
        Result := CM1('ErrRuntimeStart1', IntToStr(ResultCode)) + #13#10#13#10 + CM('ErrRuntimeStart2');
      Exit;
    end;

    if (ResultCode <> 0) and (ResultCode <> 3010) and (ResultCode <> 1641) then
    begin
      Result := CM1('ErrRuntimeInstall1', IntToStr(ResultCode)) + #13#10#13#10 + CM('ErrRuntimeInstall2');
      Exit;
    end;

    if not IsDotNetDesktop10Installed then
    begin
      Result := CM('ErrRuntimeIncomplete1') + #13#10#13#10 + CM('ErrRuntimeIncomplete2');
      Exit;
    end;
  end;
end;


var
  AppLangPage: TWizardPage;
  AppLangLabel: TNewStaticText;
  AppLangCombo: TNewComboBox;
  AppLangCodes: TStringList;
  AppLangNames: TStringList;

function GetUserDefaultUILanguage: Word;
  external 'GetUserDefaultUILanguage@kernel32.dll stdcall';

function WindowsAppLanguage: String;
var
  Primary: Word;
begin
  Primary := GetUserDefaultUILanguage and $3FF;
  case Primary of
    $09: Result := 'en';
    $13: Result := 'nl';
    $07: Result := 'de';
    $0C: Result := 'fr';
    $0A: Result := 'es';
    $10: Result := 'it';
    $16: Result := 'pt';
    $15: Result := 'pl';
    $19: Result := 'ru';
    $11: Result := 'ja';
    $12: Result := 'ko';
    $1F: Result := 'tr';
    $1D: Result := 'sv';
  else
    Result := 'en';
  end;
end;

function AppLangNativeName(Code: String): String;
begin
  if Code = 'en' then Result := 'English'
  else if Code = 'nl' then Result := 'Nederlands'
  else if Code = 'de' then Result := 'Deutsch'
  else if Code = 'fr' then Result := 'Français'
  else if Code = 'es' then Result := 'Español'
  else if Code = 'it' then Result := 'Italiano'
  else if Code = 'pt' then Result := 'Português (Brasil)'
  else if Code = 'pl' then Result := 'Polski'
  else if Code = 'ru' then Result := 'Русский'
  else if Code = 'ja' then Result := '日本語'
  else if Code = 'ko' then Result := '한국어'
  else if Code = 'tr' then Result := 'Türkçe'
  else if Code = 'sv' then Result := 'Svenska'
  else Result := Code;
end;

procedure InitializeWizard;
var
  WinCode: String;
  All: TStringList;
  I: Integer;
begin
  WinCode := WindowsAppLanguage;
  AppLangCodes := TStringList.Create;
  AppLangNames := TStringList.Create;

  AppLangPage := CreateCustomPage(wpSelectDir, CM('AppLanguage'), CM('AppLanguageDesc'));

  AppLangLabel := TNewStaticText.Create(AppLangPage);
  AppLangLabel.Parent := AppLangPage.Surface;
  AppLangLabel.Left := 0;
  AppLangLabel.Top := ScaleY(8);
  AppLangLabel.Caption := CM('AppLanguage') + ':';

  AppLangCombo := TNewComboBox.Create(AppLangPage);
  AppLangCombo.Parent := AppLangPage.Surface;
  AppLangCombo.Style := csDropDownList;
  AppLangCombo.Left := 0;
  AppLangCombo.Top := AppLangLabel.Top + AppLangLabel.Height + ScaleY(6);
  AppLangCombo.Width := ScaleX(260);

  All := TStringList.Create;
  try
    All.Add('en'); All.Add('nl'); All.Add('de'); All.Add('fr'); All.Add('es'); All.Add('it');
    All.Add('pt'); All.Add('pl'); All.Add('ru'); All.Add('ja'); All.Add('ko'); All.Add('tr'); All.Add('sv');

    // The Windows language comes first and is selected as recommended.
    AppLangCodes.Add(WinCode);
    AppLangNames.Add(AppLangNativeName(WinCode) + ' (' + CM('AppLangRecommended') + ')');
    AppLangCombo.Items.Add(AppLangNames[0]);
    for I := 0 to All.Count - 1 do
    begin
      if All[I] = WinCode then Continue;
      AppLangCodes.Add(All[I]);
      AppLangNames.Add(AppLangNativeName(All[I]));
      AppLangCombo.Items.Add(AppLangNames[AppLangNames.Count - 1]);
    end;
  finally
    All.Free;
  end;
  AppLangCombo.ItemIndex := 0;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: String;
begin
  // Silent updates keep the language that was chosen before.
  if (CurStep = ssPostInstall) and (not WizardSilent) and (AppLangCombo <> nil) and (AppLangCombo.ItemIndex >= 0) then
  begin
    Code := AppLangCodes[AppLangCombo.ItemIndex];
    RegWriteStringValue(HKCU, 'Software\TBAG', 'Language', Code);
  end;
end;
