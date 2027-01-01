// Texts of the resident (Linde.cs), of the layout results it shows, of the update check (Actualizaciones.cs)
// and of the desktop names (Escritorios.cs).
static partial class Textos {
    // ---- Resident ----
    public static string ResidenteInicioNoPermitido { get { return T(
        "Windows did not allow changing the start with Windows setting.",
        "Windows no ha permitido cambiar el inicio con Windows.",
        "Windows hat die Änderung des Starts mit Windows nicht erlaubt.",
        "Windows n'a pas autorisé la modification du démarrage avec Windows.",
        "O Windows não permitiu alterar a inicialização com o Windows.",
        "Windows non ha consentito di modificare l'avvio con Windows.",
        "Windows が Windows 起動時の実行設定の変更を許可しませんでした。",
        "Windows 不允许更改开机启动设置。"); } }

    public static string ResidenteIniciandose { get { return T(
        "Linde is already starting. Try again in a few seconds.",
        "Linde ya está iniciándose. Inténtalo de nuevo en unos segundos.",
        "Linde wird bereits gestartet. Versuche es in ein paar Sekunden erneut.",
        "Linde est déjà en cours de démarrage. Réessayez dans quelques secondes.",
        "O Linde já está iniciando. Tente novamente em alguns segundos.",
        "Linde si sta già avviando. Riprova tra qualche secondo.",
        "Linde はすでに起動中です。数秒後にもう一度お試しください。",
        "Linde 正在启动。请几秒钟后再试。"); } }

    public static string ResidenteEnMarcha { get { return T(
        "Linde is already running. Use its icon next to the Windows clock.",
        "Linde ya está en marcha. Usa su icono junto al reloj de Windows.",
        "Linde läuft bereits. Verwende das Symbol neben der Windows-Uhr.",
        "Linde est déjà en cours d'exécution. Utilisez son icône à côté de l'horloge Windows.",
        "O Linde já está em execução. Use o ícone dele ao lado do relógio do Windows.",
        "Linde è già in esecuzione. Usa la sua icona accanto all'orologio di Windows.",
        "Linde はすでに実行中です。Windows の時計の横にあるアイコンを使ってください。",
        "Linde 已在运行。请使用 Windows 时钟旁边的图标。"); } }

    public static string ResidenteOtraCopia { get { return T(
        "Another copy of Linde is already running. To open this copy, use “Exit” in the Windows tray icon.",
        "Ya se está ejecutando otra copia de Linde. Para abrir esta copia, usa «Salir» en el icono de la bandeja de Windows.",
        "Es läuft bereits eine andere Kopie von Linde. Um diese Kopie zu öffnen, wähle „Beenden“ im Symbol im Windows-Infobereich.",
        "Une autre copie de Linde est déjà en cours d'exécution. Pour ouvrir cette copie, utilisez « Quitter » dans l'icône de la zone de notification Windows.",
        "Outra cópia do Linde já está em execução. Para abrir esta cópia, use “Sair” no ícone da bandeja do Windows.",
        "È già in esecuzione un'altra copia di Linde. Per aprire questa copia, usa «Esci» nell'icona dell'area di notifica di Windows.",
        "別のコピーの Linde がすでに実行中です。このコピーを開くには、Windows の通知領域のアイコンで「終了」を選んでください。",
        "已有另一个 Linde 副本在运行。要打开此副本，请在 Windows 托盘图标中选择“退出”。"); } }

    public static string ResidentePanelNoAbre { get { return T(
        "The panel could not be opened. Use the Linde icon next to the Windows clock.",
        "No se pudo abrir el panel. Usa el icono de Linde junto al reloj de Windows.",
        "Das Panel konnte nicht geöffnet werden. Verwende das Linde-Symbol neben der Windows-Uhr.",
        "Impossible d'ouvrir le panneau. Utilisez l'icône de Linde à côté de l'horloge Windows.",
        "Não foi possível abrir o painel. Use o ícone do Linde ao lado do relógio do Windows.",
        "Impossibile aprire il pannello. Usa l'icona di Linde accanto all'orologio di Windows.",
        "パネルを開けませんでした。Windows の時計の横にある Linde のアイコンを使ってください。",
        "无法打开面板。请使用 Windows 时钟旁边的 Linde 图标。"); } }

    public static string ResidenteNoAbrir(string registro) {
        return string.Format(T(
            "Linde could not be opened. If you use the portable edition, extract the ZIP to a folder where you can save files. Log: {0}.",
            "No se pudo abrir Linde. Si usas la edición portable, extrae el ZIP en una carpeta donde puedas guardar archivos. Registro: {0}.",
            "Linde konnte nicht geöffnet werden. Wenn du die portable Edition verwendest, entpacke die ZIP-Datei in einen Ordner, in dem du Dateien speichern kannst. Protokoll: {0}.",
            "Impossible d'ouvrir Linde. Si vous utilisez l'édition portable, extrayez le ZIP dans un dossier où vous pouvez enregistrer des fichiers. Journal : {0}.",
            "Não foi possível abrir o Linde. Se você usa a edição portátil, extraia o ZIP em uma pasta onde seja possível salvar arquivos. Registro: {0}.",
            "Impossibile aprire Linde. Se usi l'edizione portatile, estrai lo ZIP in una cartella in cui puoi salvare file. Registro: {0}.",
            "Linde を開けませんでした。ポータブル版をお使いの場合は、ファイルを保存できるフォルダーに ZIP を展開してください。ログ: {0}。",
            "无法打开 Linde。如果使用便携版，请将 ZIP 解压到可以保存文件的文件夹。日志：{0}。"), registro);
    }

    public static string ResidenteEscritorioDesaparecido { get { return T(
        "a desktop that no longer exists",
        "un escritorio que ya no existe",
        "einen Desktop, den es nicht mehr gibt",
        "un bureau qui n'existe plus",
        "uma área de trabalho que não existe mais",
        "un desktop che non esiste più",
        "存在しなくなったデスクトップ",
        "已不存在的桌面"); } }

    public static string ResidenteSuEscritorio { get { return T(
        "its desktop",
        "su escritorio",
        "seinen Desktop",
        "son bureau",
        "a área de trabalho dela",
        "il suo desktop",
        "そのデスクトップ",
        "其所在的桌面"); } }

    public static string AvisoAnclada(string ventana) {
        return string.Format(T("Pinned: {0}", "Anclada: {0}", "Angeheftet: {0}", "Épinglée : {0}", "Fixada: {0}", "Agganciata: {0}", "固定しました: {0}", "已固定：{0}"), ventana);
    }
    public static string AvisoDesanclada(string ventana) {
        return string.Format(T("Unpinned: {0}", "Anclaje quitado: {0}", "Losgelöst: {0}", "Désépinglée : {0}", "Desafixada: {0}", "Sganciata: {0}", "固定を解除しました: {0}", "已取消固定：{0}"), ventana);
    }
    public static string AvisoEnviada(string ventana, string escritorio) {
        return string.Format(T("{0} → sent to {1}", "{0} → enviada a {1}", "{0} → nach {1} geschickt", "{0} → envoyée sur {1}", "{0} → enviada para {1}", "{0} → inviata a {1}", "{0} → {1} に移動しました", "{0} → 已移到 {1}"), ventana, escritorio);
    }

    public static string ResidenteEscritorioNumero(int numero) {
        return string.Format(T(
            "Desktop {0}",
            "Escritorio {0}",
            "Desktop {0}",
            "Bureau {0}",
            "Área de trabalho {0}",
            "Desktop {0}",
            "デスクトップ {0}",
            "桌面 {0}"), numero);
    }

    // ---- Layout results (shown in a tray balloon) ----
    public static string DisposicionGuardada(int total) {
        return string.Format(T(
            "Layout saved: {0} windows.",
            "Disposición guardada: {0} ventanas.",
            "Anordnung gespeichert: {0} Fenster.",
            "Disposition enregistrée : {0} fenêtres.",
            "Disposição salva: {0} janelas.",
            "Disposizione salvata: {0} finestre.",
            "配置を保存しました：{0} 個のウィンドウ。",
            "已保存布局：{0} 个窗口。"), total);
    }

    public static string MenuDeshacerDisposicion { get { return T("Undo last restore", "Deshacer la última restauración", "Letzte Wiederherstellung rückgängig machen", "Annuler la dernière restauration", "Desfazer a última restauração", "Annulla l'ultimo ripristino", "直前の復元を元に戻す", "撤销上次恢复"); } }
    public static string DeshacerNada { get { return T("There is no restore to undo.", "No hay ninguna restauración que deshacer.", "Es gibt keine Wiederherstellung rückgängig zu machen.", "Aucune restauration à annuler.", "Não há restauração para desfazer.", "Nessun ripristino da annullare.", "元に戻す復元はありません。", "没有可撤销的恢复。"); } }
    public static string EstadoGuardada(string hora, int total) { return string.Format(T("Linde · saved {0} · {1} windows", "Linde · guardada a las {0} · {1} ventanas", "Linde · gespeichert {0} · {1} Fenster", "Linde · enregistrée à {0} · {1} fenêtres", "Linde · salva às {0} · {1} janelas", "Linde · salvata alle {0} · {1} finestre", "Linde · {0} に保存 · {1} 個", "Linde · {0} 已保存 · {1} 个窗口"), hora, total); }
    public static string MenuAbrirFaltantes { get { return T("Open the missing programs…", "Abrir los programas que faltan…", "Fehlende Programme öffnen …", "Ouvrir les programmes manquants…", "Abrir os programas que faltam…", "Apri i programmi mancanti…", "開いていないプログラムを起動…", "打开缺少的程序…"); } }
    public static string FaltanTitulo { get { return T("Open missing programs", "Abrir programas que faltan", "Fehlende Programme öffnen", "Ouvrir les programmes manquants", "Abrir programas que faltam", "Apri i programmi mancanti", "開いていないプログラムを起動", "打开缺少的程序"); } }
    public static string FaltanPregunta { get { return T("These programs of the layout are not open. They start without their documents; Linde puts their windows in place as they open.", "Estos programas de la disposición no están abiertos. Arrancan sin sus documentos; Linde coloca sus ventanas al abrirse.", "Diese Programme der Anordnung sind nicht geöffnet. Sie starten ohne ihre Dokumente; Linde platziert ihre Fenster beim Öffnen.", "Ces programmes de la disposition ne sont pas ouverts. Ils démarrent sans leurs documents ; Linde place leurs fenêtres à l'ouverture.", "Estes programas da disposição não estão abertos. Eles iniciam sem seus documentos; o Linde posiciona suas janelas ao abrirem.", "Questi programmi della disposizione non sono aperti. Si avviano senza i loro documenti; Linde posiziona le loro finestre all'apertura.", "レイアウトにあるこれらのプログラムは開いていません。ドキュメントなしで起動し、ウィンドウは開いたときに Linde が配置します。", "布局中的这些程序尚未打开。它们将不带文档启动；窗口打开时由 Linde 放置。"); } }
    public static string FaltanBoton { get { return T("Open", "Abrir", "Öffnen", "Ouvrir", "Abrir", "Apri", "起動", "打开"); } }
    public static string FaltanNinguno { get { return T("No program of the layout is missing.", "No falta ningún programa de la disposición.", "Es fehlt kein Programm der Anordnung.", "Aucun programme de la disposition ne manque.", "Nenhum programa da disposição está faltando.", "Non manca nessun programma della disposizione.", "レイアウトのプログラムはすべて開いています。", "布局中的程序均已打开。"); } }
    public static string FaltanAbiertos(int n) { return string.Format(T("{0} programs started.", "{0} programas abiertos.", "{0} Programme gestartet.", "{0} programmes lancés.", "{0} programas iniciados.", "{0} programmi avviati.", "{0} 個のプログラムを起動しました。", "已启动 {0} 个程序。"), n); }
    public static string MenuDisposiciones { get { return T("Saved layouts", "Disposiciones guardadas", "Gespeicherte Anordnungen", "Dispositions enregistrées", "Disposições salvas", "Disposizioni salvate", "保存済みのレイアウト", "已保存的布局"); } }
    public static string NombradaRestaurar { get { return T("Restore", "Restaurar", "Wiederherstellen", "Rétablir", "Restaurar", "Ripristina", "復元", "恢复"); } }
    public static string NombradaReemplazar { get { return T("Replace with the current layout", "Reemplazar por la disposición actual", "Durch die aktuelle Anordnung ersetzen", "Remplacer par la disposition actuelle", "Substituir pela disposição atual", "Sostituisci con la disposizione attuale", "現在のレイアウトで置き換え", "替换为当前布局"); } }
    public static string NombradaBorrar { get { return T("Delete", "Borrar", "Löschen", "Supprimer", "Excluir", "Elimina", "削除", "删除"); } }
    public static string NombradaGuardarActual { get { return T("Save the current layout as…", "Guardar la disposición actual como…", "Aktuelle Anordnung speichern unter …", "Enregistrer la disposition actuelle sous…", "Salvar a disposição atual como…", "Salva la disposizione attuale come…", "現在のレイアウトに名前を付けて保存…", "将当前布局另存为…"); } }
    public static string NombreTitulo { get { return T("Save layout", "Guardar disposición", "Anordnung speichern", "Enregistrer la disposition", "Salvar disposição", "Salva disposizione", "レイアウトを保存", "保存布局"); } }
    public static string NombrePregunta { get { return T("Name for this layout", "Nombre de esta disposición", "Name für diese Anordnung", "Nom de cette disposition", "Nome desta disposição", "Nome di questa disposizione", "このレイアウトの名前", "此布局的名称"); } }
    public static string NombreGuardar { get { return T("Save", "Guardar", "Speichern", "Enregistrer", "Salvar", "Salva", "保存", "保存"); } }
    public static string NombreVacio { get { return T("Give the layout a name.", "Ponle un nombre a la disposición.", "Geben Sie der Anordnung einen Namen.", "Donnez un nom à la disposition.", "Dê um nome à disposição.", "Dai un nome alla disposizione.", "レイアウトに名前を付けてください。", "请为布局命名。"); } }
    public static string DisposicionNombradaGuardada(string nombre, int total) { return string.Format(T("Layout \"{0}\" saved: {1} windows.", "Disposición «{0}» guardada: {1} ventanas.", "Anordnung „{0}“ gespeichert: {1} Fenster.", "Disposition « {0} » enregistrée : {1} fenêtres.", "Disposição \"{0}\" salva: {1} janelas.", "Disposizione «{0}» salvata: {1} finestre.", "レイアウト「{0}」を保存しました: {1} 個のウィンドウ。", "已保存布局“{0}”：{1} 个窗口。"), nombre, total); }
    public static string DisposicionNombradaBorrada(string nombre) { return string.Format(T("Layout \"{0}\" deleted.", "Disposición «{0}» borrada.", "Anordnung „{0}“ gelöscht.", "Disposition « {0} » supprimée.", "Disposição \"{0}\" excluída.", "Disposizione «{0}» eliminata.", "レイアウト「{0}」を削除しました。", "已删除布局“{0}”。"), nombre); }
    public static string DisposicionNoHay { get { return T(
        "There is no saved layout for these monitors.",
        "No hay una disposición guardada para estos monitores.",
        "Für diese Monitore ist keine Anordnung gespeichert.",
        "Aucune disposition enregistrée pour ces moniteurs.",
        "Não há uma disposição salva para estes monitores.",
        "Non c'è nessuna disposizione salvata per questi monitor.",
        "このモニター構成に保存された配置はありません。",
        "没有适用于这些显示器的已保存布局。"); } }

    public static string DisposicionRecolocadas(int movidas) {
        return string.Format(T(
            "Windows repositioned: {0}.",
            "Ventanas recolocadas: {0}.",
            "Fenster neu positioniert: {0}.",
            "Fenêtres repositionnées : {0}.",
            "Janelas reposicionadas: {0}.",
            "Finestre riposizionate: {0}.",
            "再配置したウィンドウ：{0}。",
            "已重新放置的窗口：{0}。"), movidas);
    }

    // ---- Updates (tray messages) ----
    public static string ActualizacionesNoComprobada(string motivo) {
        return string.Format(T(
            "Could not check: {0}",
            "No se pudo comprobar: {0}",
            "Die Prüfung ist fehlgeschlagen: {0}",
            "Impossible de vérifier : {0}",
            "Não foi possível verificar: {0}",
            "Impossibile controllare: {0}",
            "確認できませんでした：{0}",
            "无法检查：{0}"), motivo);
    }

    public static string ActualizacionesAlDia(string version) {
        return string.Format(T(
            "You have the latest version ({0}).",
            "Ya tienes la última versión ({0}).",
            "Du hast die neueste Version ({0}).",
            "Vous avez la dernière version ({0}).",
            "Você já tem a versão mais recente ({0}).",
            "Hai già l'ultima versione ({0}).",
            "最新バージョン（{0}）をお使いです。",
            "您已使用最新版本（{0}）。"), version);
    }

    public static string ActualizacionesPortable(string version) {
        return string.Format(T(
            "This copy of Linde was not installed with the setup program. Opening the page for version {0}…",
            "Esta copia de Linde no se instaló con el programa de instalación. Abriendo la página de la versión {0}…",
            "Diese Kopie von Linde wurde nicht mit dem Installationsprogramm installiert. Die Seite der Version {0} wird geöffnet…",
            "Cette copie de Linde n'a pas été installée avec le programme d'installation. Ouverture de la page de la version {0}…",
            "Esta cópia do Linde não foi instalada com o programa de instalação. Abrindo a página da versão {0}…",
            "Questa copia di Linde non è stata installata con il programma di installazione. Apertura della pagina della versione {0}…",
            "この Linde はインストーラーでインストールされていません。バージョン {0} のページを開いています…",
            "此 Linde 副本不是通过安装程序安装的。正在打开 {0} 版本的页面…"), version);
    }

    public static string ActualizacionesDescargando(string version) {
        return string.Format(T(
            "Downloading Linde {0}…",
            "Descargando Linde {0}…",
            "Linde {0} wird heruntergeladen…",
            "Téléchargement de Linde {0}…",
            "Baixando o Linde {0}…",
            "Download di Linde {0}…",
            "Linde {0} をダウンロードしています…",
            "正在下载 Linde {0}…"), version);
    }

    public static string ActualizacionesNoDescargada(string motivo) {
        return string.Format(T(
            "Could not download: {0}",
            "No se pudo descargar: {0}",
            "Der Download ist fehlgeschlagen: {0}",
            "Impossible de télécharger : {0}",
            "Não foi possível baixar: {0}",
            "Impossibile scaricare: {0}",
            "ダウンロードできませんでした：{0}",
            "无法下载：{0}"), motivo);
    }

    public static string ActualizacionesNoInstalada(string motivo) {
        return string.Format(T(
            "Could not install: {0}",
            "No se pudo instalar: {0}",
            "Die Installation ist fehlgeschlagen: {0}",
            "Impossible d'installer : {0}",
            "Não foi possível instalar: {0}",
            "Impossibile installare: {0}",
            "インストールできませんでした：{0}",
            "无法安装：{0}"), motivo);
    }

    // ---- Updates (reasons for failure) ----
    public static string ActualizacionesManifiestoNoValido { get { return T(
        "The update manifest is not valid.",
        "El manifiesto de la actualización no es válido.",
        "Das Update-Manifest ist ungültig.",
        "Le manifeste de la mise à jour n'est pas valide.",
        "O manifesto da atualização não é válido.",
        "Il manifesto dell'aggiornamento non è valido.",
        "更新マニフェストが無効です。",
        "更新清单无效。"); } }

    public static string ActualizacionesManifiestoSinVersion { get { return T(
        "The update manifest does not contain a valid version.",
        "El manifiesto de la actualización no trae una versión válida.",
        "Das Update-Manifest enthält keine gültige Version.",
        "Le manifeste de la mise à jour ne contient pas de version valide.",
        "O manifesto da atualização não traz uma versão válida.",
        "Il manifesto dell'aggiornamento non contiene una versione valida.",
        "更新マニフェストに有効なバージョンが含まれていません。",
        "更新清单中没有有效的版本。"); } }

    public static string ActualizacionesNoEsMasNueva(string anunciada, string instalada) {
        return string.Format(T(
            "The announced update ({0}) is not newer than the installed one ({1}).",
            "La actualización anunciada ({0}) no es más nueva que la instalada ({1}).",
            "Das angekündigte Update ({0}) ist nicht neuer als die installierte Version ({1}).",
            "La mise à jour annoncée ({0}) n'est pas plus récente que celle installée ({1}).",
            "A atualização anunciada ({0}) não é mais nova que a instalada ({1}).",
            "L'aggiornamento annunciato ({0}) non è più recente di quello installato ({1}).",
            "通知された更新（{0}）は、インストール済みのバージョン（{1}）より新しくありません。",
            "公布的更新（{0}）并不比已安装的版本（{1}）新。"), anunciada, instalada);
    }

    public static string ActualizacionesVersionNoCoincide { get { return T(
        "The version in the manifest does not match the published one.",
        "La versión del manifiesto no coincide con la publicada.",
        "Die Version im Manifest stimmt nicht mit der veröffentlichten überein.",
        "La version du manifeste ne correspond pas à celle publiée.",
        "A versão do manifesto não coincide com a publicada.",
        "La versione nel manifesto non corrisponde a quella pubblicata.",
        "マニフェストのバージョンが公開されたバージョンと一致しません。",
        "清单中的版本与发布的版本不一致。"); } }

    public static string ActualizacionesArchivoAjeno { get { return T(
        "The manifest names a file that is not the Linde setup.",
        "El manifiesto nombra un archivo que no es el instalador de Linde.",
        "Das Manifest nennt eine Datei, die nicht das Linde-Installationsprogramm ist.",
        "Le manifeste désigne un fichier qui n'est pas l'installateur de Linde.",
        "O manifesto cita um arquivo que não é o instalador do Linde.",
        "Il manifesto indica un file che non è il programma di installazione di Linde.",
        "マニフェストが Linde のインストーラーではないファイルを指定しています。",
        "清单指定的文件不是 Linde 安装程序。"); } }

    public static string ActualizacionesHuellaNoValida { get { return T(
        "The manifest does not contain a valid SHA-256 hash.",
        "El manifiesto no trae una huella SHA-256 válida.",
        "Das Manifest enthält keinen gültigen SHA-256-Hash.",
        "Le manifeste ne contient pas d'empreinte SHA-256 valide.",
        "O manifesto não traz um hash SHA-256 válido.",
        "Il manifesto non contiene un hash SHA-256 valido.",
        "マニフェストに有効な SHA-256 ハッシュが含まれていません。",
        "清单中没有有效的 SHA-256 哈希值。"); } }

    public static string ActualizacionesTamanoImposible { get { return T(
        "The manifest announces a size that cannot be the setup.",
        "El manifiesto anuncia un tamaño que no puede ser el instalador.",
        "Das Manifest gibt eine Größe an, die nicht die des Installationsprogramms sein kann.",
        "Le manifeste annonce une taille qui ne peut pas être celle de l'installateur.",
        "O manifesto anuncia um tamanho que não pode ser o do instalador.",
        "Il manifesto annuncia una dimensione che non può essere quella del programma di installazione.",
        "マニフェストに記載されたサイズはインストーラーのものではありえません。",
        "清单中公布的大小不可能是安装程序的大小。"); } }

    public static string ActualizacionesSinVersionPublicada { get { return T(
        "GitHub did not return a published version.",
        "GitHub no ha devuelto una versión publicada.",
        "GitHub hat keine veröffentlichte Version zurückgegeben.",
        "GitHub n'a pas renvoyé de version publiée.",
        "O GitHub não retornou nenhuma versão publicada.",
        "GitHub non ha restituito alcuna versione pubblicata.",
        "GitHub が公開済みのバージョンを返しませんでした。",
        "GitHub 没有返回已发布的版本。"); } }

    public static string ActualizacionesInstaladorGrande { get { return T(
        "The downloaded setup is too large.",
        "El instalador descargado es demasiado grande.",
        "Das heruntergeladene Installationsprogramm ist zu groß.",
        "L'installateur téléchargé est trop volumineux.",
        "O instalador baixado é grande demais.",
        "Il programma di installazione scaricato è troppo grande.",
        "ダウンロードしたインストーラーが大きすぎます。",
        "下载的安装程序过大。"); } }

    public static string ActualizacionesInstaladorTamano { get { return T(
        "The downloaded setup does not have the announced size.",
        "El instalador descargado no tiene el tamaño anunciado.",
        "Das heruntergeladene Installationsprogramm hat nicht die angekündigte Größe.",
        "L'installateur téléchargé n'a pas la taille annoncée.",
        "O instalador baixado não tem o tamanho anunciado.",
        "Il programma di installazione scaricato non ha la dimensione annunciata.",
        "ダウンロードしたインストーラーのサイズが通知されたものと一致しません。",
        "下载的安装程序大小与公布的不一致。"); } }

    public static string ActualizacionesInstaladorHuella { get { return T(
        "The downloaded setup does not match its SHA-256 hash.",
        "El instalador descargado no coincide con su huella SHA-256.",
        "Das heruntergeladene Installationsprogramm stimmt nicht mit seinem SHA-256-Hash überein.",
        "L'installateur téléchargé ne correspond pas à son empreinte SHA-256.",
        "O instalador baixado não coincide com o hash SHA-256.",
        "Il programma di installazione scaricato non corrisponde al suo hash SHA-256.",
        "ダウンロードしたインストーラーが SHA-256 ハッシュと一致しません。",
        "下载的安装程序与其 SHA-256 哈希值不匹配。"); } }

    public static string ActualizacionesNoSePudoAbrir(string url) {
        return string.Format(T(
            "Could not open {0}.",
            "No se pudo abrir {0}.",
            "{0} konnte nicht geöffnet werden.",
            "Impossible d'ouvrir {0}.",
            "Não foi possível abrir {0}.",
            "Impossibile aprire {0}.",
            "{0} を開けませんでした。",
            "无法打开 {0}。"), url);
    }

    public static string ActualizacionesRespuestaGrande { get { return T(
        "GitHub's response is too large.",
        "La respuesta de GitHub es demasiado grande.",
        "Die Antwort von GitHub ist zu groß.",
        "La réponse de GitHub est trop volumineuse.",
        "A resposta do GitHub é grande demais.",
        "La risposta di GitHub è troppo grande.",
        "GitHub からの応答が大きすぎます。",
        "GitHub 的响应过大。"); } }

    public static string ActualizacionesSinPublicar { get { return T(
        "There is no version published on GitHub yet.",
        "Todavía no hay una versión publicada en GitHub.",
        "Auf GitHub ist noch keine Version veröffentlicht.",
        "Aucune version n'est encore publiée sur GitHub.",
        "Ainda não há uma versão publicada no GitHub.",
        "Non c'è ancora una versione pubblicata su GitHub.",
        "GitHub にはまだ公開されたバージョンがありません。",
        "GitHub 上尚未发布任何版本。"); } }

    public static string ActualizacionesGitHubRespondio(int codigo) {
        return string.Format(T(
            "GitHub responded {0}.",
            "GitHub respondió {0}.",
            "GitHub hat mit {0} geantwortet.",
            "GitHub a répondu {0}.",
            "O GitHub respondeu {0}.",
            "GitHub ha risposto {0}.",
            "GitHub が {0} を返しました。",
            "GitHub 返回了 {0}。"), codigo);
    }

    public static string ActualizacionesSinRespuesta { get { return T(
        "GitHub did not respond in time.",
        "GitHub no respondió a tiempo.",
        "GitHub hat nicht rechtzeitig geantwortet.",
        "GitHub n'a pas répondu à temps.",
        "O GitHub não respondeu a tempo.",
        "GitHub non ha risposto in tempo.",
        "GitHub から時間内に応答がありませんでした。",
        "GitHub 未在规定时间内响应。"); } }

    public static string ActualizacionesSinConexion { get { return T(
        "Could not connect to GitHub.",
        "No se pudo conectar con GitHub.",
        "Es konnte keine Verbindung zu GitHub hergestellt werden.",
        "Impossible de se connecter à GitHub.",
        "Não foi possível conectar ao GitHub.",
        "Impossibile connettersi a GitHub.",
        "GitHub に接続できませんでした。",
        "无法连接到 GitHub。"); } }
}
