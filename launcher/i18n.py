"""
Launcher texts in the game's 11 languages.

The language is taken from the game: the one it had set the last time it connected to a
Revival server and, otherwise, the language it is installed with on Steam. Without a localised game: English.
"""
import re

LANGS = ("en", "es", "ja", "fr", "it", "de", "pt", "ru", "zh-CN", "zh-TW", "ko")
# Codes the game sends when logging in (ConfigSystem.LangType)
GAME_CODES = {"JP": "ja", "JA": "ja", "EN": "en", "FR": "fr", "IT": "it", "DE": "de", "ES": "es",
              "PT": "pt", "RU": "ru", "KO": "ko", "KR": "ko", "CN": "zh-CN", "TW": "zh-TW"}
# Steam languages (appmanifest / client settings)
STEAM_CODES = {"english": "en", "spanish": "es", "latam": "es", "japanese": "ja", "french": "fr",
               "italian": "it", "german": "de", "brazilian": "pt", "portuguese": "pt", "russian": "ru",
               "koreana": "ko", "korean": "ko", "schinese": "zh-CN", "tchinese": "zh-TW"}

S = {}


def _add(lang, **kw):
    S[lang] = kw


_add("en",
     progress_btn='Your progress', progress_title='Your progress', progress_desc="Your matches, wins and points are saved on this PC. You can move them to another PC or keep a backup so you never lose them.", export_btn='Export to a file', import_btn='Import a file', backup_label='Automatic backup', backup_off='Off', backup_pick='Choose folder', backup_remove='Turn off', backup_hint="Tip: pick your OneDrive, Google Drive or Dropbox folder. A copy is saved after every session, and on another PC your progress is restored automatically when you pick the same folder.", close='Close', exported='Progress saved to {path}', imported='Done: {n} new matches added to your progress.', import_nothing="That file had no matches you didn't already have.", err_save_bad="That file isn't a CRIMESIGHT Revival progress file.", err_save_other='That file belongs to another Steam account.', err_save_write="Couldn't save the file ({err}).", backup_set='Automatic backup turned on.', backup_removed='Automatic backup turned off.', backup_restored="Progress restored from your backup: {n} new matches.", backup_saved='Progress backed up.', backup_failed="Couldn't make the backup ({err}).", err_backup_missing='Backup folder not found: {path}', reset_label='Reset profile', reset_btn='Reset profile…', reset_hint='Start from zero: deletes all your matches, stats and tutorial progress, here and everywhere your profile syncs.', reset_title='Reset your profile?', reset_text="This deletes everything: all your matches, wins, points, action points and tutorial progress, plus your match logs, server logs and profile backups on this PC. Servers and your friends' PCs drop your old profile the next time they sync with you. Progress files you exported yourself aren't deleted, but importing one won't bring anything back. This can't be undone.", reset_yes='Reset everything', cancel='Cancel', reset_done='Profile reset: everything starts from zero.', reset_sync_failed="Couldn't reach {servers} right now: it gets the reset the next time you connect.", err_reset_busy='Close the game and end the session before resetting your profile.',
     updating='Updating the launcher to version {v}…', update_failed="Couldn't update ({err}). Using the current version for now.",
     loading="Preparing the launcher…",
     tagline="Community server for people who already own the game · no Konami files included",
     steam_account="Steam account", no_steam="Open Steam and sign in",
     wins="Wins", draws="Draws", losses="Losses", points="Points",
     solo_title="Play solo", solo_desc="Play against the AI on your PC. Click the wrench next to an AI in the room to change its difficulty.",
     host_title="Host a game", host_desc="Open your game to your friends. I'll give you the address they need to join.",
     join_title="Join a friend", join_desc="Connect to a friend's game. Your progress carries over.",
     server_title="Custom server", server_desc="Join a server someone has set up, using its password if it has one.",
     solo_hint="A server starts on your PC and the game opens. Create a room and the empty seats are filled with AIs. Click the wrench next to an AI to change its difficulty.",
     play_btn="PLAY", port="Port",
     host_hint="I'll try to open your router's port automatically. If your friend can't connect, open it manually or use Tailscale, ZeroTier or Radmin VPN.",
     host_btn="OPEN GAME", friend_addr="Your friend's address", friend_ph="e.g. 83.45.120.7:18080", join_btn="JOIN",
     saved="Saved", name="Name", address="Address", server_ph="server.example.com:18080", password="Password",
     save="Save", delete="Delete", connect_btn="CONNECT",
     session_running="Session running", copy="Copy", stop_session="End session",
     game_path="Game: {path}", no_game="CRIMESIGHT not found: choose CrimeSight.exe",
     change_folder="Change game executable", restore_game="Restore original game", bug_btn="Report a bug", bug_q="This saves a zip on your Desktop with the launcher's and the game's logs and your last replay, then opens Revival's bug reports channel on Discord. Tell us there what happened and attach the zip. The logs include your Steam name and the servers you played on.", bug_yes="Save and open Discord",
     bug_saved="{name} is on your Desktop. Attach it in the Discord channel with what happened.", bug_failed="Couldn't save the bug report ({err}).",
     status_line="Online: {online} · Open rooms: {rooms} · Playing: {playing}", status_turn="Your turn: {n}", status_down="Not answering",
     revival_by="Revival by",
     copied="Address copied.", server_saved="Server saved.",
     title_solo="Solo game", title_host="Game open to friends", title_join="Connected to your friend",
     title_server="Connected to the server",
     err_busy="A session is already running.", err_no_game="Choose the game executable first.",
     err_no_steam="Open Steam and sign in with the account that owns CRIMESIGHT.", err_no_address="Enter the address.",
     stopping="Ending the session…", err_unexpected="Unexpected error: {err}",
     err_bad_folder="That file doesn't look like CRIMESIGHT's executable (CrimeSight.exe).",
     open_it_yourself="On Linux the launcher can only open the copy Steam installed. Open this one yourself now (added to Steam as a non-Steam game, Lutris, Wine…): {path}\nFor mods, open it with {opt}",
     err_finish_first="End the session first.", restored="Game restored to its original state.",
     already_original="The game was already in its original state.", loading_art="Preparing the artwork from your copy of the game… (first time only)",
     srv_local_on="Local server running.",
     opening="Opening CRIMESIGHT…", srv_stopped="Server stopped. See you next time!",
     host_upnp="Server started. Trying to open the port on your router… (UPnP)", port_opened="Port {port} is open on your router.",
     port_failed="Your router didn't let me open port {port} automatically. Open it manually (forward TCP to this PC), or use a private network (Tailscale, ZeroTier or Radmin VPN) and share that network's IP.",
     give_address="Give your friend this address: {addr}   (on the same home network: {lan})",
     host_closed="Your game is no longer open to friends, and the server has stopped.", checking="Checking {url}…",
     need_password="That server needs a password: use “Custom server”.",
     record="Your record: {w}W {d}D {l}L · {p} points",
     sync_later="Couldn't download your new matches right now ({err}). They'll be added next time you connect.",
     game_not_seen="The game didn't seem to open. You can also start it yourself from Steam.",
     game_open="The game is running. Close it to end the session.",
     err_not_revival="Something is answering at that address, but it isn't a CRIMESIGHT Revival server.",
     err_unreachable="Can't reach {url} ({reason}). Is the server running and the port open?",
     err_password="Wrong password for that server.", err_sync_rejected="The server rejected the sync ({code}).",
     err_sync_failed="Couldn't sync with {url} ({reason}).",
     ev_start="Match started", ev_win="{name} wins (+{pts} points)", ev_lose="{name} loses (+{pts} points)",
     ev_draw="{name} draws (+{pts} points)", ev_quit="{name} left the match", ev_kill="The target has been killed",
     ev_arrest="Final turn over: the villain has been arrested", ev_threat="A threat appears",
     ev_gas="A gas leak appears", ev_synced="Profile synced")

_add("es",
     progress_btn='Tu progreso', progress_title='Tu progreso', progress_desc='Tus partidas, victorias y puntos se guardan en este PC. Puedes llevártelos a otro PC o guardar una copia para no perderlos nunca.', export_btn='Exportar a un archivo', import_btn='Importar un archivo', backup_label='Copia automática', backup_off='Desactivada', backup_pick='Elegir carpeta', backup_remove='Desactivar', backup_hint='Consejo: elige tu carpeta de OneDrive, Google Drive o Dropbox. Se guarda una copia al terminar cada sesión, y en otro PC tu progreso vuelve solo al elegir la misma carpeta.', close='Cerrar', exported='Progreso guardado en {path}', imported='Hecho: {n} partidas nuevas añadidas a tu progreso.', import_nothing='Ese archivo no tenía partidas que no tuvieras ya.', err_save_bad='Ese archivo no es un progreso de CRIMESIGHT Revival.', err_save_other='Ese archivo es de otra cuenta de Steam.', err_save_write='No se pudo guardar el archivo ({err}).', backup_set='Copia automática activada.', backup_removed='Copia automática desactivada.', backup_restored='Progreso recuperado de tu copia: {n} partidas nuevas.', backup_saved='Copia del progreso guardada.', backup_failed='No se pudo hacer la copia ({err}).', err_backup_missing='No encuentro la carpeta de copia: {path}', reset_label='Reiniciar perfil', reset_btn='Reiniciar perfil…', reset_hint='Empieza de cero: borra todas tus partidas, estadísticas y el progreso del tutorial, aquí y en todos los sitios donde se sincroniza tu perfil.', reset_title='¿Reiniciar tu perfil?', reset_text='Esto lo borra todo: todas tus partidas, victorias, puntos, puntos de acción y el progreso del tutorial, además de tus registros de partidas, los registros del servidor y las copias del perfil en este PC. Los servidores y los PC de tus amigos descartan tu perfil antiguo la próxima vez que se sincronizan contigo. Los archivos de progreso que exportaste tú no se borran, pero importarlos no recupera nada. No se puede deshacer.', reset_yes='Reiniciar todo', cancel='Cancelar', reset_done='Perfil reiniciado: todo empieza de cero.', reset_sync_failed='No se pudo conectar ahora con {servers}: recibirá el reinicio la próxima vez que te conectes.', err_reset_busy='Cierra el juego y termina la sesión antes de reiniciar tu perfil.',
     updating='Actualizando el lanzador a la versión {v}…', update_failed='No se pudo actualizar ({err}); sigo con la versión actual.',
     loading="Preparando el lanzador…",
     tagline="Servidor comunitario para quien ya tiene el juego · sin archivos de Konami",
     steam_account="Cuenta de Steam", no_steam="Abre Steam e inicia sesión",
     wins="Victorias", draws="Empates", losses="Derrotas", points="Puntos",
     solo_title="Jugar solo", solo_desc="Partidas contra la IA en tu PC. Pulsa la llave inglesa junto a una IA en la sala para cambiar su dificultad.",
     host_title="Ser anfitrión", host_desc="Abre tu partida a tus amigos. Te doy la dirección para que se unan.",
     join_title="Unirme a un amigo", join_desc="Conéctate a la partida de un amigo. Tu progreso viene contigo.",
     server_title="Servidor propio", server_desc="Entra en un servidor montado por alguien, con contraseña si la tiene.",
     solo_hint="Se arranca un servidor en tu PC y se abre el juego. Crea una sala: los huecos libres los ocupan IAs. Pulsa la llave inglesa junto a una IA para cambiar su dificultad.",
     play_btn="JUGAR", port="Puerto",
     host_hint="Intentaré abrir el puerto del router yo solo. Si tu amigo no puede entrar, ábrelo a mano o usad Tailscale, ZeroTier o Radmin VPN.",
     host_btn="ABRIR PARTIDA", friend_addr="Dirección de tu amigo", friend_ph="por ejemplo 83.45.120.7:18080", join_btn="UNIRME",
     saved="Guardados", name="Nombre", address="Dirección", server_ph="servidor.ejemplo.com:18080", password="Contraseña",
     save="Guardar", delete="Eliminar", connect_btn="CONECTAR",
     session_running="Sesión en marcha", copy="Copiar", stop_session="Terminar sesión",
     game_path="Juego: {path}", no_game="No encuentro CRIMESIGHT: elige CrimeSight.exe",
     change_folder="Cambiar ejecutable del juego", restore_game="Dejar el juego original", bug_btn="Informar de un fallo", bug_q="Se guardará un zip en tu Escritorio con los registros del lanzador y del juego y tu última repetición, y se abrirá el canal de fallos de Revival en Discord. Cuéntanos allí qué pasó y adjunta el zip. Los registros incluyen tu nombre de Steam y los servidores en los que jugaste.", bug_yes="Guardar y abrir Discord",
     bug_saved="{name} está en tu Escritorio. Adjúntalo en el canal de Discord contando qué pasó.", bug_failed="No se pudo guardar el informe de fallo ({err}).",
     status_line="Conectados: {online} · Salas abiertas: {rooms} · Jugando: {playing}", status_turn="Tu turno: {n}", status_down="No responde",
     revival_by="Revival por",
     copied="Dirección copiada.", server_saved="Servidor guardado.",
     title_solo="Partida en solitario", title_host="Partida abierta para amigos", title_join="Conectado a tu amigo",
     title_server="Conectado al servidor",
     err_busy="Ya hay una sesión en marcha.", err_no_game="Primero elige el ejecutable del juego.",
     err_no_steam="Abre Steam e inicia sesión con la cuenta que tiene CRIMESIGHT.", err_no_address="Escribe la dirección.",
     stopping="Terminando la sesión…", err_unexpected="Error inesperado: {err}",
     err_bad_folder="Ese archivo no parece el ejecutable de CRIMESIGHT (CrimeSight.exe).",
     open_it_yourself="En Linux el lanzador solo puede abrir la copia que instaló Steam. Abre tú esta ahora (añadida a Steam como juego que no es de Steam, Lutris, Wine…): {path}\nPara los mods, ábrela con {opt}",
     err_finish_first="Termina antes la sesión.", restored="Juego devuelto a su estado original.",
     already_original="El juego ya estaba en su estado original.", loading_art="Preparando las ilustraciones desde tu copia del juego… (solo la primera vez)",
     srv_local_on="Servidor local en marcha.",
     opening="Abriendo CRIMESIGHT…", srv_stopped="Servidor parado. ¡Hasta la próxima!",
     host_upnp="Servidor abierto. Intentando abrir el puerto en el router… (UPnP)", port_opened="Puerto {port} abierto en el router.",
     port_failed="El router no ha dejado abrir el puerto {port} automáticamente. Ábrelo a mano (reenviar TCP a este PC) o usad una red privada (Tailscale, ZeroTier o Radmin VPN) y pasa la IP de esa red.",
     give_address="Pásale a tu amigo esta dirección: {addr}   (en tu misma casa: {lan})",
     host_closed="Partida cerrada para amigos y servidor parado.", checking="Comprobando {url}…",
     need_password="Ese servidor pide contraseña: usa «Servidor propio».",
     record="Tu registro: {w}V {d}E {l}D · {p} puntos",
     sync_later="No se han podido descargar tus partidas nuevas ({err}). Se añadirán la próxima vez que te conectes.",
     game_not_seen="No he visto abrirse el juego; si lo abres tú desde Steam también vale.",
     game_open="El juego está abierto. Ciérralo para terminar la sesión.",
     err_not_revival="Ahí responde algo, pero no es un servidor de CRIMESIGHT Revival.",
     err_unreachable="No llego a {url} ({reason}). ¿Está el servidor encendido y el puerto abierto?",
     err_password="Contraseña incorrecta para ese servidor.", err_sync_rejected="El servidor rechazó la sincronización ({code}).",
     err_sync_failed="No pude sincronizar con {url} ({reason}).",
     ev_start="Empieza la partida", ev_win="{name} gana (+{pts} puntos)", ev_lose="{name} pierde (+{pts} puntos)",
     ev_draw="{name} empata (+{pts} puntos)", ev_quit="{name} abandona la partida", ev_kill="El objetivo ha muerto",
     ev_arrest="Fin del turno final: el asesino ha sido detenido", ev_threat="Aparece una amenaza",
     ev_gas="Aparece un escape de gas", ev_synced="Perfil sincronizado")

_add("fr",
     progress_btn="Votre progression", progress_title="Votre progression", progress_desc="Vos parties, victoires et points sont enregistrés sur ce PC. Vous pouvez les emporter sur un autre PC ou garder une copie pour ne jamais les perdre.", export_btn='Exporter dans un fichier', import_btn='Importer un fichier', backup_label='Sauvegarde automatique', backup_off='Désactivée', backup_pick='Choisir un dossier', backup_remove='Désactiver', backup_hint="Astuce : choisissez votre dossier OneDrive, Google Drive ou Dropbox. Une copie est faite après chaque session, et sur un autre PC votre progression revient toute seule en choisissant le même dossier.", close='Fermer', exported='Progression enregistrée dans {path}', imported="Terminé : {n} nouvelles parties ajoutées à votre progression.", import_nothing="Ce fichier ne contenait aucune partie que vous n'aviez pas déjà.", err_save_bad="Ce fichier n'est pas une progression CRIMESIGHT Revival.", err_save_other='Ce fichier appartient à un autre compte Steam.', err_save_write="Impossible d'enregistrer le fichier ({err}).", backup_set='Sauvegarde automatique activée.', backup_removed='Sauvegarde automatique désactivée.', backup_restored="Progression récupérée depuis votre sauvegarde : {n} nouvelles parties.", backup_saved='Progression sauvegardée.', backup_failed='Impossible de faire la sauvegarde ({err}).', err_backup_missing='Dossier de sauvegarde introuvable : {path}', reset_label='Réinitialiser le profil', reset_btn='Réinitialiser le profil…', reset_hint="Repartir de zéro : supprime toutes vos parties, statistiques et votre progression du tutoriel, ici et partout où votre profil se synchronise.", reset_title="Réinitialiser votre profil ?", reset_text="Tout sera supprimé : toutes vos parties, victoires, points, points d'action et votre progression du tutoriel, ainsi que vos journaux de parties, les journaux du serveur et les copies du profil sur ce PC. Les serveurs et les PC de vos amis abandonnent votre ancien profil la prochaine fois qu'ils se synchronisent avec vous. Les fichiers de progression que vous avez exportés vous-même ne sont pas supprimés, mais les importer ne ramène rien. C'est irréversible.", reset_yes='Tout réinitialiser', cancel='Annuler', reset_done='Profil réinitialisé : tout repart de zéro.', reset_sync_failed="Impossible de joindre {servers} pour le moment : il recevra la réinitialisation à votre prochaine connexion.", err_reset_busy="Fermez le jeu et terminez la session avant de réinitialiser votre profil.",
     updating='Mise à jour du lanceur vers la version {v}…', update_failed='Mise à jour impossible ({err}) ; la version actuelle est conservée.',
     loading="Préparation du lanceur…",
     tagline="Serveur communautaire pour ceux qui possèdent déjà le jeu · aucun fichier de Konami",
     steam_account="Compte Steam", no_steam="Ouvrez Steam et connectez-vous",
     wins="Victoires", draws="Égalités", losses="Défaites", points="Points",
     solo_title="Jouer en solo", solo_desc="Des parties contre l'IA sur votre PC. Cliquez sur la clé à molette à côté d'une IA dans le salon pour changer sa difficulté.",
     host_title="Héberger", host_desc="Ouvrez votre partie à vos amis. Je vous donne l'adresse pour qu'ils vous rejoignent.",
     join_title="Rejoindre un ami", join_desc="Connectez-vous à la partie d'un ami. Votre progression vous suit.",
     server_title="Serveur privé", server_desc="Rejoignez un serveur installé par quelqu'un, avec mot de passe s'il en a un.",
     solo_hint="Un serveur démarre sur votre PC et le jeu s'ouvre. Créez un salon : les places libres sont occupées par des IA. Cliquez sur la clé à molette à côté d'une IA pour changer sa difficulté.",
     play_btn="JOUER", port="Port",
     host_hint="J'essaierai d'ouvrir le port de votre routeur automatiquement. Si votre ami ne peut pas entrer, ouvrez-le à la main ou utilisez Tailscale, ZeroTier ou Radmin VPN.",
     host_btn="OUVRIR LA PARTIE", friend_addr="Adresse de votre ami", friend_ph="ex. 83.45.120.7:18080", join_btn="REJOINDRE",
     saved="Enregistrés", name="Nom", address="Adresse", server_ph="serveur.exemple.com:18080", password="Mot de passe",
     save="Enregistrer", delete="Supprimer", connect_btn="SE CONNECTER",
     session_running="Session en cours", copy="Copier", stop_session="Terminer la session",
     game_path="Jeu : {path}", no_game="CRIMESIGHT introuvable : choisissez CrimeSight.exe",
     change_folder="Changer l'exécutable du jeu", restore_game="Restaurer le jeu d'origine", bug_btn="Signaler un bug", bug_q="Un zip sera enregistré sur votre Bureau avec les journaux du lanceur et du jeu et votre dernier replay, puis le salon des bugs de Revival s'ouvrira sur Discord. Racontez-y ce qui s'est passé et joignez le zip. Les journaux contiennent votre nom Steam et les serveurs où vous avez joué.", bug_yes="Enregistrer et ouvrir Discord",
     bug_saved="{name} est sur votre Bureau. Joignez-le dans le salon Discord en expliquant ce qui s'est passé.", bug_failed="Impossible d'enregistrer le rapport de bug ({err}).",
     status_line="En ligne : {online} · Salles ouvertes : {rooms} · En partie : {playing}", status_turn="À vous de jouer : {n}", status_down="Ne répond pas",
     revival_by="Revival par",
     copied="Adresse copiée.", server_saved="Serveur enregistré.",
     title_solo="Partie en solo", title_host="Partie ouverte aux amis", title_join="Connecté à votre ami",
     title_server="Connecté au serveur",
     err_busy="Une session est déjà en cours.", err_no_game="Choisissez d'abord l'exécutable du jeu.",
     err_no_steam="Ouvrez Steam et connectez-vous avec le compte qui possède CRIMESIGHT.", err_no_address="Saisissez l'adresse.",
     stopping="Fin de la session…", err_unexpected="Erreur inattendue : {err}",
     err_bad_folder="Ce fichier ne semble pas être l'exécutable de CRIMESIGHT (CrimeSight.exe).",
     open_it_yourself="Sur Linux, le lanceur ne peut ouvrir que la copie installée par Steam. Ouvrez celle-ci vous-même maintenant (ajoutée à Steam comme jeu non-Steam, Lutris, Wine…) : {path}\nPour les mods, ouvrez-la avec {opt}",
     err_finish_first="Terminez d'abord la session.", restored="Jeu restauré à son état d'origine.",
     already_original="Le jeu était déjà dans son état d'origine.", loading_art="Préparation des illustrations à partir de votre copie du jeu… (première fois seulement)",
     srv_local_on="Serveur local démarré.",
     opening="Ouverture de CRIMESIGHT…", srv_stopped="Serveur arrêté. À la prochaine !",
     host_upnp="Serveur ouvert. Tentative d'ouverture du port du routeur… (UPnP)", port_opened="Port {port} ouvert sur le routeur.",
     port_failed="Le routeur n'a pas permis d'ouvrir le port {port} automatiquement. Ouvrez-le à la main (redirection TCP vers ce PC) ou utilisez un réseau privé (Tailscale, ZeroTier ou Radmin VPN) et partagez l'IP de ce réseau.",
     give_address="Donnez cette adresse à votre ami : {addr}   (même réseau domestique : {lan})",
     host_closed="Partie fermée aux amis et serveur arrêté.", checking="Vérification de {url}…",
     need_password="Ce serveur demande un mot de passe : utilisez « Serveur privé ».",
     record="Votre bilan : {w}V {d}N {l}D · {p} points",
     sync_later="Impossible de récupérer vos nouvelles parties maintenant ({err}). Elles seront ajoutées à votre prochaine connexion.",
     game_not_seen="Je n'ai pas vu le jeu s'ouvrir ; le lancer vous-même depuis Steam fonctionne aussi.",
     game_open="Le jeu est lancé. Fermez-le pour terminer la session.",
     err_not_revival="Quelque chose répond, mais ce n'est pas un serveur CRIMESIGHT Revival.",
     err_unreachable="Impossible de joindre {url} ({reason}). Le serveur est-il allumé et le port ouvert ?",
     err_password="Mot de passe incorrect pour ce serveur.", err_sync_rejected="Le serveur a refusé la synchronisation ({code}).",
     err_sync_failed="Impossible de synchroniser avec {url} ({reason}).",
     ev_start="La partie commence", ev_win="{name} gagne (+{pts} points)", ev_lose="{name} perd (+{pts} points)",
     ev_draw="{name} fait égalité (+{pts} points)", ev_quit="{name} a quitté la partie", ev_kill="La cible a été tuée",
     ev_arrest="Fin du dernier tour : l'assassin a été arrêté", ev_threat="Une menace apparaît",
     ev_gas="Une fuite de gaz apparaît", ev_synced="Profil synchronisé")

_add("it",
     progress_btn='I tuoi progressi', progress_title='I tuoi progressi', progress_desc='Le tue partite, vittorie e punti sono salvati su questo PC. Puoi portarli su un altro PC o tenerne una copia per non perderli mai.', export_btn='Esporta in un file', import_btn='Importa un file', backup_label='Backup automatico', backup_off='Disattivato', backup_pick='Scegli cartella', backup_remove='Disattiva', backup_hint='Consiglio: scegli la tua cartella di OneDrive, Google Drive o Dropbox. Viene salvata una copia alla fine di ogni sessione e, su un altro PC, i progressi tornano da soli scegliendo la stessa cartella.', close='Chiudi', exported='Progressi salvati in {path}', imported='Fatto: {n} nuove partite aggiunte ai tuoi progressi.', import_nothing='Quel file non conteneva partite che non avessi già.', err_save_bad='Quel file non è un salvataggio di CRIMESIGHT Revival.', err_save_other='Quel file appartiene a un altro account Steam.', err_save_write='Impossibile salvare il file ({err}).', backup_set='Backup automatico attivato.', backup_removed='Backup automatico disattivato.', backup_restored='Progressi recuperati dal backup: {n} nuove partite.', backup_saved='Backup dei progressi salvato.', backup_failed='Impossibile fare il backup ({err}).', err_backup_missing='Cartella di backup non trovata: {path}', reset_label='Reimposta profilo', reset_btn='Reimposta profilo…', reset_hint='Ricomincia da zero: elimina tutte le tue partite, statistiche e i progressi del tutorial, qui e ovunque il tuo profilo si sincronizza.', reset_title='Reimpostare il tuo profilo?', reset_text='Verrà eliminato tutto: tutte le tue partite, vittorie, punti, punti azione e i progressi del tutorial, oltre ai registri delle partite, ai registri del server e alle copie del profilo su questo PC. I server e i PC dei tuoi amici scartano il tuo vecchio profilo la prossima volta che si sincronizzano con te. I file dei progressi che hai esportato tu non vengono eliminati, ma importarli non riporta indietro nulla. Non si può annullare.', reset_yes='Reimposta tutto', cancel='Annulla', reset_done='Profilo reimpostato: tutto riparte da zero.', reset_sync_failed='Impossibile raggiungere {servers} ora: riceverà la reimpostazione la prossima volta che ti colleghi.', err_reset_busy='Chiudi il gioco e termina la sessione prima di reimpostare il profilo.',
     updating='Aggiornamento del launcher alla versione {v}…', update_failed='Impossibile aggiornare ({err}); continuo con la versione attuale.',
     loading="Preparazione del launcher…",
     tagline="Server della community per chi possiede già il gioco · nessun file di Konami",
     steam_account="Account Steam", no_steam="Apri Steam ed effettua l'accesso",
     wins="Vittorie", draws="Pareggi", losses="Sconfitte", points="Punti",
     solo_title="Gioca da solo", solo_desc="Partite contro l'IA sul tuo PC. Premi la chiave inglese accanto a un'IA nella stanza per cambiarne la difficoltà.",
     host_title="Ospita", host_desc="Apri la tua partita agli amici. Ti do l'indirizzo per farli entrare.",
     join_title="Unisciti a un amico", join_desc="Collegati alla partita di un amico. I tuoi progressi vengono con te.",
     server_title="Server privato", server_desc="Entra in un server allestito da qualcuno, con password se ne ha una.",
     solo_hint="Si avvia un server sul tuo PC e si apre il gioco. Crea una stanza: i posti liberi vengono occupati dalle IA. Premi la chiave inglese accanto a un'IA per cambiarne la difficoltà.",
     play_btn="GIOCA", port="Porta",
     host_hint="Proverò ad aprire la porta del router da solo. Se il tuo amico non riesce a entrare, aprila a mano o usate Tailscale, ZeroTier o Radmin VPN.",
     host_btn="APRI PARTITA", friend_addr="Indirizzo del tuo amico", friend_ph="es. 83.45.120.7:18080", join_btn="UNISCITI",
     saved="Salvati", name="Nome", address="Indirizzo", server_ph="server.esempio.com:18080", password="Password",
     save="Salva", delete="Elimina", connect_btn="CONNETTI",
     session_running="Sessione in corso", copy="Copia", stop_session="Termina sessione",
     game_path="Gioco: {path}", no_game="CRIMESIGHT non trovato: scegli CrimeSight.exe",
     change_folder="Cambia eseguibile del gioco", restore_game="Ripristina il gioco originale", bug_btn="Segnala un bug", bug_q="Verrà salvato uno zip sul Desktop con i log del launcher e del gioco e il tuo ultimo replay, poi si aprirà il canale dei bug di Revival su Discord. Raccontaci lì cosa è successo e allega lo zip. I log contengono il tuo nome Steam e i server su cui hai giocato.", bug_yes="Salva e apri Discord",
     bug_saved="{name} è sul Desktop. Allegalo nel canale Discord spiegando cosa è successo.", bug_failed="Impossibile salvare la segnalazione ({err}).",
     status_line="Online: {online} · Stanze aperte: {rooms} · In partita: {playing}", status_turn="Tocca a te: {n}", status_down="Non risponde",
     revival_by="Revival di",
     copied="Indirizzo copiato.", server_saved="Server salvato.",
     title_solo="Partita in solitario", title_host="Partita aperta agli amici", title_join="Connesso al tuo amico",
     title_server="Connesso al server",
     err_busy="C'è già una sessione in corso.", err_no_game="Prima scegli l'eseguibile del gioco.",
     err_no_steam="Apri Steam e accedi con l'account che possiede CRIMESIGHT.", err_no_address="Scrivi l'indirizzo.",
     stopping="Chiusura della sessione…", err_unexpected="Errore imprevisto: {err}",
     err_bad_folder="Quel file non sembra l'eseguibile di CRIMESIGHT (CrimeSight.exe).",
     open_it_yourself="Su Linux il launcher può aprire solo la copia installata da Steam. Apri tu questa adesso (aggiunta a Steam come gioco non di Steam, Lutris, Wine…): {path}\nPer i mod, aprila con {opt}",
     err_finish_first="Prima termina la sessione.", restored="Gioco riportato allo stato originale.",
     already_original="Il gioco era già nello stato originale.", loading_art="Preparazione delle illustrazioni dalla tua copia del gioco… (solo la prima volta)",
     srv_local_on="Server locale avviato.",
     opening="Apertura di CRIMESIGHT…", srv_stopped="Server fermato. Alla prossima!",
     host_upnp="Server aperto. Provo ad aprire la porta del router… (UPnP)", port_opened="Porta {port} aperta sul router.",
     port_failed="Il router non ha permesso di aprire la porta {port} automaticamente. Aprila a mano (inoltro TCP a questo PC) o usate una rete privata (Tailscale, ZeroTier o Radmin VPN) e condividi l'IP di quella rete.",
     give_address="Dai al tuo amico questo indirizzo: {addr}   (stessa rete di casa: {lan})",
     host_closed="Partita chiusa agli amici e server fermato.", checking="Verifica di {url}…",
     need_password="Quel server richiede una password: usa «Server privato».",
     record="Il tuo record: {w}V {d}P {l}S · {p} punti",
     sync_later="Non è stato possibile scaricare le tue nuove partite ({err}). Verranno aggiunte al prossimo collegamento.",
     game_not_seen="Non ho visto aprirsi il gioco; puoi anche avviarlo tu da Steam.",
     game_open="Il gioco è in esecuzione. Chiudilo per terminare la sessione.",
     err_not_revival="Lì risponde qualcosa, ma non è un server CRIMESIGHT Revival.",
     err_unreachable="Impossibile raggiungere {url} ({reason}). Il server è acceso e la porta aperta?",
     err_password="Password errata per quel server.", err_sync_rejected="Il server ha rifiutato la sincronizzazione ({code}).",
     err_sync_failed="Impossibile sincronizzarsi con {url} ({reason}).",
     ev_start="La partita inizia", ev_win="{name} vince (+{pts} punti)", ev_lose="{name} perde (+{pts} punti)",
     ev_draw="{name} pareggia (+{pts} punti)", ev_quit="{name} ha abbandonato la partita", ev_kill="Il bersaglio è stato ucciso",
     ev_arrest="Fine dell'ultimo turno: l'aggressore è stato arrestato", ev_threat="Appare una minaccia",
     ev_gas="Appare una fuga di gas", ev_synced="Profilo sincronizzato")

_add("de",
     progress_btn='Dein Fortschritt', progress_title='Dein Fortschritt', progress_desc='Deine Spiele, Siege und Punkte werden auf diesem PC gespeichert. Du kannst sie auf einen anderen PC mitnehmen oder eine Kopie behalten, damit nichts verloren geht.', export_btn='In Datei exportieren', import_btn='Datei importieren', backup_label='Automatische Sicherung', backup_off='Aus', backup_pick='Ordner wählen', backup_remove='Ausschalten', backup_hint='Tipp: Wähle deinen OneDrive-, Google-Drive- oder Dropbox-Ordner. Nach jeder Sitzung wird eine Kopie gespeichert, und auf einem anderen PC kommt dein Fortschritt von selbst zurück, wenn du denselben Ordner wählst.', close='Schließen', exported='Fortschritt gespeichert unter {path}', imported='Fertig: {n} neue Spiele zu deinem Fortschritt hinzugefügt.', import_nothing='Diese Datei enthielt keine Spiele, die du nicht schon hattest.', err_save_bad='Diese Datei ist kein CRIMESIGHT-Revival-Fortschritt.', err_save_other='Diese Datei gehört zu einem anderen Steam-Konto.', err_save_write='Datei konnte nicht gespeichert werden ({err}).', backup_set='Automatische Sicherung eingeschaltet.', backup_removed='Automatische Sicherung ausgeschaltet.', backup_restored='Fortschritt aus deiner Sicherung wiederhergestellt: {n} neue Spiele.', backup_saved='Fortschritt gesichert.', backup_failed='Sicherung fehlgeschlagen ({err}).', err_backup_missing='Sicherungsordner nicht gefunden: {path}', reset_label='Profil zurücksetzen', reset_btn='Profil zurücksetzen…', reset_hint='Von vorn beginnen: löscht alle deine Spiele, Statistiken und deinen Tutorial-Fortschritt, hier und überall, wo dein Profil synchronisiert wird.', reset_title='Dein Profil zurücksetzen?', reset_text='Damit wird alles gelöscht: alle deine Spiele, Siege, Punkte, Aktionspunkte und dein Tutorial-Fortschritt, dazu deine Spielprotokolle, die Serverprotokolle und die Profilsicherungen auf diesem PC. Server und die PCs deiner Freunde verwerfen dein altes Profil, sobald sie sich das nächste Mal mit dir synchronisieren. Fortschrittsdateien, die du selbst exportiert hast, werden nicht gelöscht, aber ein Import bringt nichts zurück. Das kann nicht rückgängig gemacht werden.', reset_yes='Alles zurücksetzen', cancel='Abbrechen', reset_done='Profil zurückgesetzt: alles beginnt bei null.', reset_sync_failed='{servers} ist gerade nicht erreichbar: das Zurücksetzen kommt dort an, wenn du dich das nächste Mal verbindest.', err_reset_busy='Schließe das Spiel und beende die Sitzung, bevor du dein Profil zurücksetzt.',
     updating='Launcher wird auf Version {v} aktualisiert…', update_failed='Aktualisierung fehlgeschlagen ({err}); die aktuelle Version wird weiter verwendet.',
     loading="Launcher wird vorbereitet…",
     tagline="Community-Server für alle, die das Spiel bereits besitzen · ohne Dateien von Konami",
     steam_account="Steam-Konto", no_steam="Öffne Steam und melde dich an",
     wins="Siege", draws="Unentschieden", losses="Niederlagen", points="Punkte",
     solo_title="Allein spielen", solo_desc="Spiele gegen die KI auf deinem PC. Klicke im Raum auf den Schraubenschlüssel neben einer KI, um ihren Schwierigkeitsgrad zu ändern.",
     host_title="Hosten", host_desc="Öffne dein Spiel für Freunde. Ich gebe dir die Adresse, damit sie beitreten können.",
     join_title="Freund beitreten", join_desc="Verbinde dich mit dem Spiel eines Freundes. Dein Fortschritt kommt mit.",
     server_title="Eigener Server", server_desc="Tritt einem Server bei, den jemand eingerichtet hat – mit Passwort, falls nötig.",
     solo_hint="Auf deinem PC startet ein Server und das Spiel öffnet sich. Erstelle einen Raum: Freie Plätze werden mit KIs besetzt. Klicke auf den Schraubenschlüssel neben einer KI, um ihren Schwierigkeitsgrad zu ändern.",
     play_btn="SPIELEN", port="Port",
     host_hint="Ich versuche, den Port deines Routers automatisch zu öffnen. Kommt dein Freund nicht rein, öffne ihn manuell oder nutzt Tailscale, ZeroTier oder Radmin VPN.",
     host_btn="SPIEL ÖFFNEN", friend_addr="Adresse deines Freundes", friend_ph="z. B. 83.45.120.7:18080", join_btn="BEITRETEN",
     saved="Gespeichert", name="Name", address="Adresse", server_ph="server.beispiel.de:18080", password="Passwort",
     save="Speichern", delete="Löschen", connect_btn="VERBINDEN",
     session_running="Sitzung läuft", copy="Kopieren", stop_session="Sitzung beenden",
     game_path="Spiel: {path}", no_game="CRIMESIGHT nicht gefunden: wähle CrimeSight.exe aus",
     change_folder="Spiel-EXE ändern", restore_game="Originalspiel wiederherstellen", bug_btn="Fehler melden", bug_q="Auf deinem Desktop wird ein Zip mit den Protokollen des Launchers und des Spiels und deiner letzten Wiederholung gespeichert, dann öffnet sich Revivals Kanal für Fehlermeldungen auf Discord. Beschreibe dort, was passiert ist, und hänge das Zip an. Die Protokolle enthalten deinen Steam-Namen und die Server, auf denen du gespielt hast.", bug_yes="Speichern und Discord öffnen",
     bug_saved="{name} liegt auf deinem Desktop. Hänge es im Discord-Kanal an und beschreibe, was passiert ist.", bug_failed="Die Fehlermeldung konnte nicht gespeichert werden ({err}).",
     status_line="Online: {online} · Offene Räume: {rooms} · Im Spiel: {playing}", status_turn="Du bist dran: {n}", status_down="Antwortet nicht",
     revival_by="Revival von",
     copied="Adresse kopiert.", server_saved="Server gespeichert.",
     title_solo="Einzelspiel", title_host="Spiel für Freunde geöffnet", title_join="Mit deinem Freund verbunden",
     title_server="Mit dem Server verbunden",
     err_busy="Es läuft bereits eine Sitzung.", err_no_game="Wähle zuerst die EXE-Datei des Spiels.",
     err_no_steam="Öffne Steam und melde dich mit dem Konto an, das CRIMESIGHT besitzt.", err_no_address="Gib die Adresse ein.",
     stopping="Sitzung wird beendet…", err_unexpected="Unerwarteter Fehler: {err}",
     err_bad_folder="Diese Datei scheint nicht die EXE von CRIMESIGHT zu sein (CrimeSight.exe).",
     open_it_yourself="Unter Linux kann der Launcher nur die von Steam installierte Kopie starten. Starte diese jetzt selbst (in Steam als steamfremdes Spiel hinzugefügt, Lutris, Wine…): {path}\nFür Mods starte sie mit {opt}",
     err_finish_first="Beende zuerst die Sitzung.", restored="Spiel in den Originalzustand zurückversetzt.",
     already_original="Das Spiel war bereits im Originalzustand.", loading_art="Bilder werden aus deiner Spielkopie vorbereitet… (nur beim ersten Mal)",
     srv_local_on="Lokaler Server läuft.",
     opening="CRIMESIGHT wird gestartet…", srv_stopped="Server gestoppt. Bis zum nächsten Mal!",
     host_upnp="Server offen. Versuche, den Router-Port zu öffnen… (UPnP)", port_opened="Port {port} am Router geöffnet.",
     port_failed="Der Router hat das automatische Öffnen von Port {port} nicht erlaubt. Öffne ihn manuell (TCP an diesen PC weiterleiten) oder nutzt ein privates Netz (Tailscale, ZeroTier oder Radmin VPN) und gib die IP dieses Netzes weiter.",
     give_address="Gib deinem Freund diese Adresse: {addr}   (im selben Heimnetz: {lan})",
     host_closed="Spiel für Freunde geschlossen und Server gestoppt.", checking="Prüfe {url}…",
     need_password="Dieser Server verlangt ein Passwort: nutze „Eigener Server“.",
     record="Deine Bilanz: {w}S {d}U {l}N · {p} Punkte",
     sync_later="Deine neuen Spiele konnten gerade nicht heruntergeladen werden ({err}). Sie werden bei der nächsten Verbindung hinzugefügt.",
     game_not_seen="Ich habe das Spiel nicht starten sehen; du kannst es auch selbst über Steam starten.",
     game_open="Das Spiel läuft. Schließe es, um die Sitzung zu beenden.",
     err_not_revival="Dort antwortet etwas, aber es ist kein CRIMESIGHT-Revival-Server.",
     err_unreachable="{url} ist nicht erreichbar ({reason}). Läuft der Server und ist der Port offen?",
     err_password="Falsches Passwort für diesen Server.", err_sync_rejected="Der Server hat die Synchronisierung abgelehnt ({code}).",
     err_sync_failed="Synchronisierung mit {url} fehlgeschlagen ({reason}).",
     ev_start="Das Spiel beginnt", ev_win="{name} gewinnt (+{pts} Punkte)", ev_lose="{name} verliert (+{pts} Punkte)",
     ev_draw="{name} spielt unentschieden (+{pts} Punkte)", ev_quit="{name} hat das Spiel verlassen", ev_kill="Das Ziel wurde getötet",
     ev_arrest="Letzter Zug vorbei: Der Schurke wurde verhaftet", ev_threat="Eine Bedrohung taucht auf",
     ev_gas="Ein Gasleck tritt auf", ev_synced="Profil synchronisiert")

_add("pt",
     progress_btn='Seu progresso', progress_title='Seu progresso', progress_desc='Suas partidas, vitórias e pontos ficam salvos neste PC. Você pode levá-los para outro PC ou guardar uma cópia para nunca perdê-los.', export_btn='Exportar para um arquivo', import_btn='Importar um arquivo', backup_label='Cópia automática', backup_off='Desativada', backup_pick='Escolher pasta', backup_remove='Desativar', backup_hint='Dica: escolha sua pasta do OneDrive, Google Drive ou Dropbox. Uma cópia é salva ao fim de cada sessão e, em outro PC, seu progresso volta sozinho ao escolher a mesma pasta.', close='Fechar', exported='Progresso salvo em {path}', imported='Pronto: {n} partidas novas adicionadas ao seu progresso.', import_nothing='Esse arquivo não tinha partidas que você já não tivesse.', err_save_bad='Esse arquivo não é um progresso do CRIMESIGHT Revival.', err_save_other='Esse arquivo é de outra conta Steam.', err_save_write='Não foi possível salvar o arquivo ({err}).', backup_set='Cópia automática ativada.', backup_removed='Cópia automática desativada.', backup_restored='Progresso recuperado da sua cópia: {n} partidas novas.', backup_saved='Cópia do progresso salva.', backup_failed='Não foi possível fazer a cópia ({err}).', err_backup_missing='Pasta de cópia não encontrada: {path}', reset_label='Redefinir perfil', reset_btn='Redefinir perfil…', reset_hint='Recomece do zero: apaga todas as suas partidas, estatísticas e o progresso do tutorial, aqui e em todo lugar onde seu perfil é sincronizado.', reset_title='Redefinir seu perfil?', reset_text='Isso apaga tudo: todas as suas partidas, vitórias, pontos, pontos de ação e o progresso do tutorial, além dos registros de partidas, dos registros do servidor e das cópias do perfil neste PC. Os servidores e os PCs dos seus amigos descartam seu perfil antigo na próxima vez que sincronizarem com você. Os arquivos de progresso que você mesmo exportou não são apagados, mas importá-los não traz nada de volta. Isso não pode ser desfeito.', reset_yes='Redefinir tudo', cancel='Cancelar', reset_done='Perfil redefinido: tudo recomeça do zero.', reset_sync_failed='Não foi possível alcançar {servers} agora: ele receberá a redefinição na próxima vez que você se conectar.', err_reset_busy='Feche o jogo e encerre a sessão antes de redefinir seu perfil.',
     updating="Atualizando o launcher para a versão {v}…", update_failed='Não foi possível atualizar ({err}); continuo com a versão atual.',
     loading="Preparando o launcher…",
     tagline="Servidor da comunidade para quem já tem o jogo · sem arquivos da Konami",
     steam_account="Conta Steam", no_steam="Abra a Steam e faça login",
     wins="Vitórias", draws="Empates", losses="Derrotas", points="Pontos",
     solo_title="Jogar sozinho", solo_desc="Partidas contra a IA no seu PC. Clique na chave inglesa ao lado de uma IA na sala para mudar a dificuldade dela.",
     host_title="Ser o host", host_desc="Abra sua partida para os amigos. Eu te passo o endereço para eles entrarem.",
     join_title="Entrar com um amigo", join_desc="Conecte-se à partida de um amigo. Seu progresso vai junto.",
     server_title="Servidor próprio", server_desc="Entre em um servidor montado por alguém, com senha se tiver.",
     solo_hint="Um servidor é iniciado no seu PC e o jogo abre. Crie uma sala: as vagas livres são ocupadas por IAs. Clique na chave inglesa ao lado de uma IA para mudar a dificuldade dela.",
     play_btn="JOGAR", port="Porta",
     host_hint="Vou tentar abrir a porta do roteador sozinho. Se seu amigo não conseguir entrar, abra-a manualmente ou usem Tailscale, ZeroTier ou Radmin VPN.",
     host_btn="ABRIR PARTIDA", friend_addr="Endereço do seu amigo", friend_ph="por exemplo 83.45.120.7:18080", join_btn="ENTRAR",
     saved="Salvos", name="Nome", address="Endereço", server_ph="servidor.exemplo.com:18080", password="Senha",
     save="Salvar", delete="Excluir", connect_btn="CONECTAR",
     session_running="Sessão em andamento", copy="Copiar", stop_session="Encerrar sessão",
     game_path="Jogo: {path}", no_game="CRIMESIGHT não encontrado: escolha o CrimeSight.exe",
     change_folder="Mudar executável do jogo", restore_game="Restaurar o jogo original", bug_btn="Relatar um bug", bug_q="Um zip será salvo na sua Área de Trabalho com os registros do launcher e do jogo e seu último replay, e o canal de bugs do Revival abrirá no Discord. Conte lá o que aconteceu e anexe o zip. Os registros incluem seu nome na Steam e os servidores em que você jogou.", bug_yes="Salvar e abrir o Discord",
     bug_saved="{name} está na sua Área de Trabalho. Anexe-o no canal do Discord contando o que aconteceu.", bug_failed="Não foi possível salvar o relatório de bug ({err}).",
     status_line="Online: {online} · Salas abertas: {rooms} · Jogando: {playing}", status_turn="Sua vez: {n}", status_down="Não responde",
     revival_by="Revival por",
     copied="Endereço copiado.", server_saved="Servidor salvo.",
     title_solo="Partida solo", title_host="Partida aberta para amigos", title_join="Conectado ao seu amigo",
     title_server="Conectado ao servidor",
     err_busy="Já há uma sessão em andamento.", err_no_game="Primeiro escolha o executável do jogo.",
     err_no_steam="Abra a Steam e entre com a conta que tem CRIMESIGHT.", err_no_address="Digite o endereço.",
     stopping="Encerrando a sessão…", err_unexpected="Erro inesperado: {err}",
     err_bad_folder="Esse arquivo não parece ser o executável do CRIMESIGHT (CrimeSight.exe).",
     open_it_yourself="No Linux o launcher só consegue abrir a cópia instalada pela Steam. Abra esta você mesmo agora (adicionada à Steam como jogo não Steam, Lutris, Wine…): {path}\nPara os mods, abra com {opt}",
     err_finish_first="Encerre a sessão primeiro.", restored="Jogo restaurado ao estado original.",
     already_original="O jogo já estava no estado original.", loading_art="Preparando as ilustrações a partir da sua cópia do jogo… (só na primeira vez)",
     srv_local_on="Servidor local em execução.",
     opening="Abrindo CRIMESIGHT…", srv_stopped="Servidor parado. Até a próxima!",
     host_upnp="Servidor aberto. Tentando abrir a porta no roteador… (UPnP)", port_opened="Porta {port} aberta no roteador.",
     port_failed="O roteador não deixou abrir a porta {port} automaticamente. Abra-a manualmente (redirecionar TCP para este PC) ou usem uma rede privada (Tailscale, ZeroTier ou Radmin VPN) e passe o IP dessa rede.",
     give_address="Passe este endereço ao seu amigo: {addr}   (na mesma rede de casa: {lan})",
     host_closed="Partida fechada para amigos e servidor parado.", checking="Verificando {url}…",
     need_password="Esse servidor pede senha: use «Servidor próprio».",
     record="Seu histórico: {w}V {d}E {l}D · {p} pontos",
     sync_later="Não foi possível baixar suas novas partidas agora ({err}). Elas serão adicionadas na próxima vez que você se conectar.",
     game_not_seen="Não vi o jogo abrir; abrir você mesmo pela Steam também funciona.",
     game_open="O jogo está aberto. Feche-o para encerrar a sessão.",
     err_not_revival="Algo responde ali, mas não é um servidor do CRIMESIGHT Revival.",
     err_unreachable="Não consigo acessar {url} ({reason}). O servidor está ligado e a porta aberta?",
     err_password="Senha incorreta para esse servidor.", err_sync_rejected="O servidor recusou a sincronização ({code}).",
     err_sync_failed="Não foi possível sincronizar com {url} ({reason}).",
     ev_start="A partida começa", ev_win="{name} vence (+{pts} pontos)", ev_lose="{name} perde (+{pts} pontos)",
     ev_draw="{name} empata (+{pts} pontos)", ev_quit="{name} abandonou a partida", ev_kill="O alvo foi morto",
     ev_arrest="Fim do último turno: o assassino foi preso", ev_threat="Surge uma ameaça",
     ev_gas="Surge um vazamento de gás", ev_synced="Perfil sincronizado")

_add("ru",
     progress_btn='Ваш прогресс', progress_title='Ваш прогресс', progress_desc='Ваши партии, победы и очки хранятся на этом ПК. Их можно перенести на другой ПК или сохранить копию, чтобы ничего не потерять.', export_btn='Экспорт в файл', import_btn='Импорт файла', backup_label='Автоматическая копия', backup_off='Выключена', backup_pick='Выбрать папку', backup_remove='Выключить', backup_hint='Совет: выберите папку OneDrive, Google Drive или Dropbox. Копия сохраняется после каждой сессии, а на другом ПК прогресс вернётся сам, если выбрать ту же папку.', close='Закрыть', exported='Прогресс сохранён в {path}', imported='Готово: добавлено новых партий: {n}.', import_nothing='В этом файле нет партий, которых у вас ещё нет.', err_save_bad='Это не файл прогресса CRIMESIGHT Revival.', err_save_other='Этот файл принадлежит другому аккаунту Steam.', err_save_write='Не удалось сохранить файл ({err}).', backup_set='Автоматическая копия включена.', backup_removed='Автоматическая копия выключена.', backup_restored='Прогресс восстановлен из копии: новых партий: {n}.', backup_saved='Копия прогресса сохранена.', backup_failed='Не удалось сделать копию ({err}).', err_backup_missing='Папка для копии не найдена: {path}', reset_label='Сбросить профиль', reset_btn='Сбросить профиль…', reset_hint='Начать с нуля: удаляет все ваши партии, статистику и прогресс обучения — здесь и везде, где синхронизируется ваш профиль.', reset_title='Сбросить ваш профиль?', reset_text='Будет удалено всё: все ваши партии, победы, очки, очки действий и прогресс обучения, а также журналы партий, журналы сервера и резервные копии профиля на этом ПК. Серверы и ПК ваших друзей удалят ваш старый профиль при следующей синхронизации с вами. Файлы прогресса, которые вы экспортировали сами, не удаляются, но их импорт ничего не вернёт. Это нельзя отменить.', reset_yes='Сбросить всё', cancel='Отмена', reset_done='Профиль сброшен: всё начинается с нуля.', reset_sync_failed='Сейчас не удалось связаться с {servers}: сброс дойдёт туда при следующем подключении.', err_reset_busy='Закройте игру и завершите сеанс перед сбросом профиля.',
     updating='Обновление лаунчера до версии {v}…', update_failed='Не удалось обновить ({err}); используется текущая версия.',
     loading="Подготовка лаунчера…",
     tagline="Сервер сообщества для тех, у кого уже есть игра · без файлов Konami",
     steam_account="Аккаунт Steam", no_steam="Откройте Steam и войдите",
     wins="Победы", draws="Ничьи", losses="Поражения", points="Очки",
     solo_title="Играть одному", solo_desc="Партии против ИИ на вашем ПК. Нажмите гаечный ключ рядом с ИИ в комнате, чтобы сменить его сложность.",
     host_title="Стать организатором", host_desc="Откройте игру для друзей. Я дам адрес, по которому они подключатся.",
     join_title="К другу", join_desc="Подключитесь к игре друга. Ваш прогресс останется с вами.",
     server_title="Свой сервер", server_desc="Зайдите на сервер, который кто-то поднял, — с паролем, если он есть.",
     solo_hint="На вашем ПК запускается сервер и открывается игра. Создайте комнату: свободные места займут ИИ. Нажмите гаечный ключ рядом с ИИ, чтобы сменить его сложность.",
     play_btn="ИГРАТЬ", port="Порт",
     host_hint="Я попробую открыть порт на роутере сам. Если друг не может подключиться, откройте его вручную или используйте Tailscale, ZeroTier или Radmin VPN.",
     host_btn="ОТКРЫТЬ ИГРУ", friend_addr="Адрес друга", friend_ph="например 83.45.120.7:18080", join_btn="ПОДКЛЮЧИТЬСЯ",
     saved="Сохранённые", name="Название", address="Адрес", server_ph="server.example.com:18080", password="Пароль",
     save="Сохранить", delete="Удалить", connect_btn="ПОДКЛЮЧИТЬСЯ",
     session_running="Сеанс идёт", copy="Копировать", stop_session="Завершить сеанс",
     game_path="Игра: {path}", no_game="CRIMESIGHT не найдена: выберите CrimeSight.exe",
     change_folder="Сменить exe-файл игры", restore_game="Вернуть исходную игру", bug_btn="Сообщить об ошибке", bug_q="На рабочем столе будет сохранён zip с журналами лаунчера и игры и вашим последним повтором, затем откроется канал ошибок Revival в Discord. Расскажите там, что случилось, и приложите zip. В журналах есть ваше имя в Steam и серверы, на которых вы играли.", bug_yes="Сохранить и открыть Discord",
     bug_saved="{name} на рабочем столе. Приложите его в канале Discord и опишите, что случилось.", bug_failed="Не удалось сохранить отчёт об ошибке ({err}).",
     status_line="В сети: {online} · Открытые комнаты: {rooms} · Играют: {playing}", status_turn="Ваш ход: {n}", status_down="Не отвечает",
     revival_by="Revival от",
     copied="Адрес скопирован.", server_saved="Сервер сохранён.",
     title_solo="Одиночная игра", title_host="Игра открыта для друзей", title_join="Подключено к другу",
     title_server="Подключено к серверу",
     err_busy="Сеанс уже запущен.", err_no_game="Сначала выберите exe-файл игры.",
     err_no_steam="Откройте Steam и войдите в аккаунт, где есть CRIMESIGHT.", err_no_address="Введите адрес.",
     stopping="Завершение сеанса…", err_unexpected="Непредвиденная ошибка: {err}",
     err_bad_folder="Этот файл не похож на исполняемый файл CRIMESIGHT (CrimeSight.exe).",
     open_it_yourself="В Linux лаунчер может запустить только копию, установленную Steam. Запустите эту сами (добавив в Steam как стороннюю игру, через Lutris, Wine…): {path}\nДля модов запускайте её с {opt}",
     err_finish_first="Сначала завершите сеанс.", restored="Игра возвращена в исходное состояние.",
     already_original="Игра уже была в исходном состоянии.", loading_art="Подготовка иллюстраций из вашей копии игры… (только в первый раз)",
     srv_local_on="Локальный сервер запущен.",
     opening="Запуск CRIMESIGHT…", srv_stopped="Сервер остановлен. До встречи!",
     host_upnp="Сервер открыт. Пробую открыть порт на роутере… (UPnP)", port_opened="Порт {port} открыт на роутере.",
     port_failed="Роутер не дал открыть порт {port} автоматически. Откройте его вручную (проброс TCP на этот ПК) или используйте частную сеть (Tailscale, ZeroTier или Radmin VPN) и передайте IP этой сети.",
     give_address="Передайте другу этот адрес: {addr}   (в той же домашней сети: {lan})",
     host_closed="Игра закрыта для друзей, сервер остановлен.", checking="Проверка {url}…",
     need_password="Этот сервер требует пароль: используйте «Свой сервер».",
     record="Ваша статистика: {w} побед, {d} ничьих, {l} поражений · {p} очков",
     sync_later="Не удалось загрузить ваши новые партии ({err}). Они добавятся при следующем подключении.",
     game_not_seen="Я не увидел запуска игры; можно запустить её самому из Steam.",
     game_open="Игра запущена. Закройте её, чтобы завершить сеанс.",
     err_not_revival="Там что-то отвечает, но это не сервер CRIMESIGHT Revival.",
     err_unreachable="Не удаётся подключиться к {url} ({reason}). Сервер включён и порт открыт?",
     err_password="Неверный пароль для этого сервера.", err_sync_rejected="Сервер отклонил синхронизацию ({code}).",
     err_sync_failed="Не удалось синхронизироваться с {url} ({reason}).",
     ev_start="Партия началась", ev_win="{name} побеждает (+{pts} очков)", ev_lose="{name} проигрывает (+{pts} очков)",
     ev_draw="{name}: ничья (+{pts} очков)", ev_quit="{name} покинул партию", ev_kill="Жертва убита",
     ev_arrest="Последний ход окончен: убийца арестован", ev_threat="Появляется угроза",
     ev_gas="Появляется утечка газа", ev_synced="Профиль синхронизирован")

_add("ja",
     progress_btn='進行状況', progress_title='進行状況', progress_desc='対戦・勝利・ポイントはこのPCに保存されています。別のPCに移したり、失わないようにコピーを残したりできます。', export_btn='ファイルに書き出す', import_btn='ファイルを読み込む', backup_label='自動バックアップ', backup_off='オフ', backup_pick='フォルダを選ぶ', backup_remove='オフにする', backup_hint='ヒント：OneDrive、Google ドライブ、Dropbox のフォルダを選んでください。セッション終了ごとにコピーが保存され、別のPCでも同じフォルダを選べば進行状況が自動で戻ります。', close='閉じる', exported='進行状況を保存しました：{path}', imported='完了：新しい対戦を {n} 件追加しました。', import_nothing='このファイルには新しい対戦がありませんでした。', err_save_bad='CRIMESIGHT Revival の進行状況ファイルではありません。', err_save_other='このファイルは別の Steam アカウントのものです。', err_save_write='ファイルを保存できませんでした（{err}）。', backup_set='自動バックアップをオンにしました。', backup_removed='自動バックアップをオフにしました。', backup_restored='バックアップから進行状況を復元しました：新しい対戦 {n} 件。', backup_saved='進行状況をバックアップしました。', backup_failed='バックアップできませんでした（{err}）。', err_backup_missing='バックアップ先のフォルダが見つかりません：{path}', reset_label='プロフィールをリセット', reset_btn='プロフィールをリセット…', reset_hint='ゼロからやり直す：すべての対戦、戦績、チュートリアルの進行を、このPCとプロフィールが同期されるすべての場所から削除します。', reset_title='プロフィールをリセットしますか？', reset_text='すべて削除されます：すべての対戦、勝利、ポイント、アクションポイント、チュートリアルの進行に加え、このPC上の対戦ログ、サーバーログ、プロフィールのバックアップも削除されます。サーバーやフレンドのPCは、次にあなたと同期したときに古いプロフィールを破棄します。自分でエクスポートした進行ファイルは削除されませんが、インポートしても何も戻りません。この操作は元に戻せません。', reset_yes='すべてリセット', cancel='キャンセル', reset_done='プロフィールをリセットしました：すべてゼロからです。', reset_sync_failed='{servers} に今は接続できません：次に接続したときにリセットが反映されます。', err_reset_busy='プロフィールをリセットする前に、ゲームを閉じてセッションを終了してください。',
     updating='ランチャーをバージョン {v} に更新しています…', update_failed='更新できませんでした（{err}）。現在のバージョンを使います。',
     loading="ランチャーを準備しています…",
     tagline="ゲームを持っている人のためのコミュニティサーバー · KONAMIのファイルは含みません",
     steam_account="Steamアカウント", no_steam="Steamを起動してログインしてください",
     wins="勝利", draws="引き分け", losses="敗北", points="ポイント",
     solo_title="ひとりで遊ぶ", solo_desc="PCでAIと対戦します。ルームでAIの横のレンチを押すと難易度を変えられます。",
     host_title="ルームのオーナーになる", host_desc="友達にゲームを公開します。参加用のアドレスをお知らせします。",
     join_title="友達に参加", join_desc="友達のゲームに接続します。進行状況も一緒に引き継がれます。",
     server_title="独自サーバー", server_desc="誰かが立てたサーバーに接続します。パスワードがあれば入力してください。",
     solo_hint="PCでサーバーが起動し、ゲームが開きます。ルームを作成すると空き枠はAIが埋めます。AIの横のレンチを押すと難易度を変えられます。",
     play_btn="プレイ", port="ポート",
     host_hint="ルーターのポートを自動で開けてみます。友達が入れない場合は手動で開けるか、Tailscale・ZeroTier・Radmin VPNを使ってください。",
     host_btn="ゲームを公開", friend_addr="友達のアドレス", friend_ph="例: 83.45.120.7:18080", join_btn="参加",
     saved="保存済み", name="名前", address="アドレス", server_ph="server.example.com:18080", password="パスワード",
     save="保存", delete="削除", connect_btn="接続",
     session_running="セッション中", copy="コピー", stop_session="セッションを終了",
     game_path="ゲーム: {path}", no_game="CRIMESIGHTが見つかりません: CrimeSight.exeを選んでください",
     change_folder="ゲームの実行ファイルを変更", restore_game="ゲームを元に戻す", bug_btn="不具合を報告", bug_q="ランチャーとゲームのログ、最新のリプレイを zip にまとめてデスクトップに保存し、Discord の Revival 不具合報告チャンネルを開きます。何が起きたかを書いて zip を添付してください。ログには Steam の名前と遊んだサーバーが含まれます。", bug_yes="保存して Discord を開く",
     bug_saved="{name} をデスクトップに保存しました。何が起きたかと一緒に Discord のチャンネルに添付してください。", bug_failed="不具合報告を保存できませんでした（{err}）。",
     status_line="オンライン: {online} · 募集中のルーム: {rooms} · 対戦中: {playing}", status_turn="あなたの番: {n}", status_down="応答なし",
     revival_by="Revival 制作:",
     copied="アドレスをコピーしました。", server_saved="サーバーを保存しました。",
     title_solo="ソロプレイ", title_host="友達に公開中", title_join="友達に接続中", title_server="サーバーに接続中",
     err_busy="すでにセッションが実行中です。", err_no_game="先にゲームの実行ファイルを選んでください。",
     err_no_steam="Steamを起動し、CRIMESIGHTを持っているアカウントでログインしてください。", err_no_address="アドレスを入力してください。",
     stopping="セッションを終了しています…", err_unexpected="予期しないエラー: {err}",
     err_bad_folder="そのファイルはCRIMESIGHTの実行ファイル（CrimeSight.exe）ではないようです。",
     open_it_yourself="Linuxでは、ランチャーはSteamがインストールしたゲームしか起動できません。こちらは今すぐご自分で起動してください（非Steamゲームとしてライブラリに追加、Lutris、Wineなど）：{path}\nMODを使うには {opt} を付けて起動してください",
     err_finish_first="先にセッションを終了してください。", restored="ゲームを元の状態に戻しました。",
     already_original="ゲームはすでに元の状態です。", loading_art="お持ちのゲームからイラストを準備しています…（初回のみ）",
     srv_local_on="ローカルサーバーを起動しました。",
     opening="CRIMESIGHTを起動しています…", srv_stopped="サーバーを停止しました。またね！",
     host_upnp="サーバーを公開しました。ルーターのポートを開けています…（UPnP）", port_opened="ルーターのポート {port} を開けました。",
     port_failed="ルーターがポート {port} の自動開放を許可しませんでした。手動で開ける（このPCへTCPを転送）か、プライベートネットワーク（Tailscale・ZeroTier・Radmin VPN）を使い、そのIPを伝えてください。",
     give_address="友達にこのアドレスを伝えてください: {addr}   （同じ家のネットワーク: {lan}）",
     host_closed="友達への公開を終了し、サーバーを停止しました。", checking="{url} を確認しています…",
     need_password="そのサーバーにはパスワードが必要です:「独自サーバー」を使ってください。",
     record="あなたの戦績: {w}勝 {d}分 {l}敗 · {p}ポイント",
     sync_later="新しい対戦記録を今はダウンロードできませんでした（{err}）。次回接続時に追加されます。",
     game_not_seen="ゲームの起動を確認できませんでした。Steamから自分で起動しても大丈夫です。",
     game_open="ゲームを実行中です。閉じるとセッションが終了します。",
     err_not_revival="応答はありますが、CRIMESIGHT Revivalのサーバーではありません。",
     err_unreachable="{url} に接続できません（{reason}）。サーバーが起動し、ポートが開いているか確認してください。",
     err_password="そのサーバーのパスワードが違います。", err_sync_rejected="サーバーが同期を拒否しました（{code}）。",
     err_sync_failed="{url} と同期できませんでした（{reason}）。",
     ev_start="対戦開始", ev_win="{name} の勝利（+{pts}ポイント）", ev_lose="{name} の敗北（+{pts}ポイント）",
     ev_draw="{name} は引き分け（+{pts}ポイント）", ev_quit="{name} が対戦から離脱しました", ev_kill="ターゲットが殺害されました",
     ev_arrest="最終ターン終了: キラーを逮捕しました", ev_threat="脅威が現れました",
     ev_gas="ガス漏れが発生しました", ev_synced="プロフィールを同期しました")

_add("ko",
     progress_btn='내 진행 상황', progress_title='내 진행 상황', progress_desc='대전, 승리, 포인트는 이 PC에 저장됩니다. 다른 PC로 옮기거나 잃어버리지 않도록 사본을 보관할 수 있습니다.', export_btn='파일로 내보내기', import_btn='파일 가져오기', backup_label='자동 백업', backup_off='꺼짐', backup_pick='폴더 선택', backup_remove='끄기', backup_hint='팁: OneDrive, Google Drive 또는 Dropbox 폴더를 선택하세요. 세션이 끝날 때마다 사본이 저장되고, 다른 PC에서 같은 폴더를 선택하면 진행 상황이 자동으로 돌아옵니다.', close='닫기', exported='진행 상황을 저장했습니다: {path}', imported='완료: 새 대전 {n}개를 추가했습니다.', import_nothing='이 파일에는 새로운 대전이 없습니다.', err_save_bad='CRIMESIGHT Revival 진행 상황 파일이 아닙니다.', err_save_other='이 파일은 다른 Steam 계정의 것입니다.', err_save_write='파일을 저장할 수 없습니다 ({err}).', backup_set='자동 백업을 켰습니다.', backup_removed='자동 백업을 껐습니다.', backup_restored='백업에서 진행 상황을 복구했습니다: 새 대전 {n}개.', backup_saved='진행 상황을 백업했습니다.', backup_failed='백업할 수 없습니다 ({err}).', err_backup_missing='백업 폴더를 찾을 수 없습니다: {path}', reset_label='프로필 초기화', reset_btn='프로필 초기화…', reset_hint='처음부터 다시: 모든 대전, 전적, 튜토리얼 진행을 이 PC와 프로필이 동기화되는 모든 곳에서 삭제합니다.', reset_title='프로필을 초기화할까요?', reset_text='모든 것이 삭제됩니다: 모든 대전, 승리, 포인트, 액션 포인트, 튜토리얼 진행과 함께 이 PC의 대전 기록, 서버 로그, 프로필 백업도 삭제됩니다. 서버와 친구의 PC는 다음에 당신과 동기화할 때 이전 프로필을 버립니다. 직접 내보낸 진행 파일은 삭제되지 않지만, 가져와도 아무것도 복원되지 않습니다. 되돌릴 수 없습니다.', reset_yes='모두 초기화', cancel='취소', reset_done='프로필이 초기화되었습니다: 모든 것이 처음부터 시작됩니다.', reset_sync_failed='지금은 {servers}에 연결할 수 없습니다: 다음에 접속할 때 초기화가 반영됩니다.', err_reset_busy='프로필을 초기화하기 전에 게임을 닫고 세션을 종료하세요.',
     updating='런처를 {v} 버전으로 업데이트하는 중…', update_failed='업데이트하지 못했습니다({err}). 현재 버전을 계속 사용합니다.',
     loading="런처를 준비하는 중…",
     tagline="게임을 이미 가진 사람을 위한 커뮤니티 서버 · Konami 파일 미포함",
     steam_account="Steam 계정", no_steam="Steam을 열고 로그인하세요",
     wins="승리", draws="무승부", losses="패배", points="포인트",
     solo_title="혼자 플레이", solo_desc="PC에서 AI와 대전합니다. 방에서 AI 옆의 렌치를 누르면 난이도가 바뀝니다.",
     host_title="방장 되기", host_desc="친구에게 게임을 엽니다. 참가할 주소를 알려 드립니다.",
     join_title="친구에게 참가", join_desc="친구의 게임에 접속합니다. 진행 상황도 함께 따라갑니다.",
     server_title="개인 서버", server_desc="누군가 운영하는 서버에 접속합니다. 비밀번호가 있으면 입력하세요.",
     solo_hint="PC에서 서버가 시작되고 게임이 열립니다. 방을 만들면 빈자리는 AI가 채웁니다. AI 옆의 렌치를 누르면 난이도가 바뀝니다.",
     play_btn="플레이", port="포트",
     host_hint="공유기 포트를 자동으로 열어 보겠습니다. 친구가 들어오지 못하면 직접 열거나 Tailscale, ZeroTier, Radmin VPN을 사용하세요.",
     host_btn="게임 열기", friend_addr="친구의 주소", friend_ph="예: 83.45.120.7:18080", join_btn="참가",
     saved="저장됨", name="이름", address="주소", server_ph="server.example.com:18080", password="비밀번호",
     save="저장", delete="삭제", connect_btn="접속",
     session_running="세션 진행 중", copy="복사", stop_session="세션 종료",
     game_path="게임: {path}", no_game="CRIMESIGHT를 찾을 수 없습니다: CrimeSight.exe를 선택하세요",
     change_folder="게임 실행 파일 변경", restore_game="원래 게임으로 되돌리기", bug_btn="버그 신고", bug_q="런처와 게임의 로그, 마지막 리플레이를 zip으로 바탕 화면에 저장하고 Discord의 Revival 버그 신고 채널을 엽니다. 무슨 일이 있었는지 적고 zip을 첨부해 주세요. 로그에는 Steam 이름과 플레이한 서버가 들어 있습니다.", bug_yes="저장하고 Discord 열기",
     bug_saved="{name} 파일이 바탕 화면에 있습니다. 무슨 일이 있었는지와 함께 Discord 채널에 첨부해 주세요.", bug_failed="버그 신고를 저장하지 못했습니다 ({err}).",
     status_line="접속: {online} · 열린 방: {rooms} · 대전 중: {playing}", status_turn="당신의 차례: {n}", status_down="응답 없음",
     revival_by="Revival 제작:",
     copied="주소를 복사했습니다.", server_saved="서버를 저장했습니다.",
     title_solo="솔로 플레이", title_host="친구에게 공개 중", title_join="친구에게 접속됨", title_server="서버에 접속됨",
     err_busy="이미 세션이 진행 중입니다.", err_no_game="먼저 게임 실행 파일을 선택하세요.",
     err_no_steam="Steam을 열고 CRIMESIGHT를 가진 계정으로 로그인하세요.", err_no_address="주소를 입력하세요.",
     stopping="세션을 종료하는 중…", err_unexpected="예상치 못한 오류: {err}",
     err_bad_folder="그 파일은 CRIMESIGHT 실행 파일(CrimeSight.exe)이 아닌 것 같습니다.",
     open_it_yourself="Linux에서는 런처가 Steam이 설치한 게임만 실행할 수 있습니다. 이 게임은 지금 직접 실행해 주세요(Steam에 비 Steam 게임으로 추가, Lutris, Wine 등): {path}\n모드를 쓰려면 {opt} 설정으로 실행하세요",
     err_finish_first="먼저 세션을 종료하세요.", restored="게임을 원래 상태로 되돌렸습니다.",
     already_original="게임이 이미 원래 상태입니다.", loading_art="보유한 게임에서 일러스트를 준비하는 중… (처음 한 번만)",
     srv_local_on="로컬 서버가 실행 중입니다.",
     opening="CRIMESIGHT를 실행하는 중…", srv_stopped="서버를 멈췄습니다. 다음에 또 만나요!",
     host_upnp="서버를 열었습니다. 공유기 포트를 여는 중… (UPnP)", port_opened="공유기의 {port} 포트를 열었습니다.",
     port_failed="공유기가 {port} 포트를 자동으로 열지 못하게 했습니다. 직접 열거나(이 PC로 TCP 포워딩) 개인 네트워크(Tailscale, ZeroTier, Radmin VPN)를 사용해 그 IP를 알려 주세요.",
     give_address="친구에게 이 주소를 알려 주세요: {addr}   (같은 집 네트워크: {lan})",
     host_closed="친구 공개를 닫고 서버를 멈췄습니다.", checking="{url} 확인 중…",
     need_password="그 서버는 비밀번호가 필요합니다: '개인 서버'를 사용하세요.",
     record="내 전적: {w}승 {d}무 {l}패 · {p}포인트",
     sync_later="새 게임 기록을 지금은 내려받지 못했습니다({err}). 다음 접속 때 추가됩니다.",
     game_not_seen="게임이 실행되는 것을 확인하지 못했습니다. Steam에서 직접 실행해도 됩니다.",
     game_open="게임이 실행 중입니다. 게임을 닫으면 세션이 종료됩니다.",
     err_not_revival="응답은 있지만 CRIMESIGHT Revival 서버가 아닙니다.",
     err_unreachable="{url}에 연결할 수 없습니다({reason}). 서버가 켜져 있고 포트가 열려 있나요?",
     err_password="그 서버의 비밀번호가 틀렸습니다.", err_sync_rejected="서버가 동기화를 거부했습니다({code}).",
     err_sync_failed="{url}와(과) 동기화하지 못했습니다({reason}).",
     ev_start="대전 시작", ev_win="{name} 승리(+{pts}포인트)", ev_lose="{name} 패배(+{pts}포인트)",
     ev_draw="{name} 무승부(+{pts}포인트)", ev_quit="{name}이(가) 대전을 떠났습니다", ev_kill="타깃이 살해되었습니다",
     ev_arrest="마지막 턴 종료: 킬러가 체포되었습니다", ev_threat="위협이 나타났습니다",
     ev_gas="가스 누출이 발생했습니다", ev_synced="프로필을 동기화했습니다")

_add("zh-CN",
     progress_btn='我的进度', progress_title='我的进度', progress_desc='你的对战、胜场和积分保存在这台电脑上。你可以把它们带到另一台电脑，或保留一份副本以免丢失。', export_btn='导出到文件', import_btn='导入文件', backup_label='自动备份', backup_off='已关闭', backup_pick='选择文件夹', backup_remove='关闭', backup_hint='提示：选择你的 OneDrive、Google 云端硬盘或 Dropbox 文件夹。每次会话结束都会保存一份副本，在另一台电脑上选择同一个文件夹，进度会自动恢复。', close='关闭', exported='进度已保存到 {path}', imported='完成：已添加 {n} 场新对战。', import_nothing='该文件中没有你尚未拥有的对战。', err_save_bad='该文件不是 CRIMESIGHT Revival 进度文件。', err_save_other='该文件属于另一个 Steam 账号。', err_save_write='无法保存文件（{err}）。', backup_set='已开启自动备份。', backup_removed='已关闭自动备份。', backup_restored='已从备份恢复进度：{n} 场新对战。', backup_saved='进度已备份。', backup_failed='无法备份（{err}）。', err_backup_missing='找不到备份文件夹：{path}', reset_label='重置档案', reset_btn='重置档案…', reset_hint='从零开始：删除你的所有对战、战绩和教程进度，包括本机以及档案同步到的所有地方。', reset_title='要重置你的档案吗？', reset_text='这将删除一切：你的所有对战、胜场、积分、行动积分和教程进度，以及本机上的对战日志、服务器日志和档案备份。服务器和好友的电脑会在下次与你同步时丢弃你的旧档案。你自己导出的进度文件不会被删除，但导入它们也不会恢复任何内容。此操作无法撤销。', reset_yes='全部重置', cancel='取消', reset_done='档案已重置：一切从零开始。', reset_sync_failed='暂时无法连接 {servers}：下次连接时会收到重置。', err_reset_busy='重置档案前，请先关闭游戏并结束会话。',
     updating='正在将启动器更新到 {v} 版…', update_failed='无法更新（{err}），继续使用当前版本。',
     loading="正在准备启动器…",
     tagline="面向已拥有游戏玩家的社区服务器 · 不含任何 Konami 文件",
     steam_account="Steam 账号", no_steam="请打开 Steam 并登录",
     wins="胜利", draws="平局", losses="失败", points="积分",
     solo_title="单人游玩", solo_desc="在你的电脑上与 AI 对战。在房间中点击 AI 旁的扳手即可更改其难度。",
     host_title="创建主机", host_desc="向好友开放你的对战。我会给你一个地址供他们加入。",
     join_title="加入好友", join_desc="连接到好友的对战。你的进度会一起带过去。",
     server_title="自建服务器", server_desc="加入他人搭建的服务器，如有密码请填写。",
     solo_hint="将在你的电脑上启动服务器并打开游戏。创建房间后，空位会由 AI 补上。点击 AI 旁的扳手即可更改其难度。",
     play_btn="开始游戏", port="端口",
     host_hint="我会尝试自动打开路由器端口。如果好友无法进入，请手动打开，或使用 Tailscale、ZeroTier 或 Radmin VPN。",
     host_btn="开放对战", friend_addr="好友的地址", friend_ph="例如 83.45.120.7:18080", join_btn="加入",
     saved="已保存", name="名称", address="地址", server_ph="server.example.com:18080", password="密码",
     save="保存", delete="删除", connect_btn="连接",
     session_running="会话进行中", copy="复制", stop_session="结束会话",
     game_path="游戏：{path}", no_game="未找到 CRIMESIGHT：请选择 CrimeSight.exe",
     change_folder="更改游戏可执行文件", restore_game="恢复原版游戏", bug_btn="报告问题", bug_q="将把启动器和游戏的日志以及你最近的回放打包成 zip 保存到桌面，然后打开 Discord 上 Revival 的问题反馈频道。请在那里说明发生了什么并附上 zip。日志中包含你的 Steam 名称和你玩过的服务器。", bug_yes="保存并打开 Discord",
     bug_saved="{name} 已保存到桌面。请在 Discord 频道中附上它并说明发生了什么。", bug_failed="无法保存问题报告（{err}）。",
     status_line="在线: {online} · 开放房间: {rooms} · 对战中: {playing}", status_turn="轮到你了: {n}", status_down="无响应",
     revival_by="Revival 作者",
     copied="地址已复制。", server_saved="服务器已保存。",
     title_solo="单人对战", title_host="已向好友开放", title_join="已连接到好友", title_server="已连接到服务器",
     err_busy="已有会话在进行中。", err_no_game="请先选择游戏的可执行文件。",
     err_no_steam="请打开 Steam 并使用拥有 CRIMESIGHT 的账号登录。", err_no_address="请输入地址。",
     stopping="正在结束会话…", err_unexpected="意外错误：{err}",
     err_bad_folder="该文件似乎不是 CRIMESIGHT 的可执行文件（CrimeSight.exe）。",
     open_it_yourself="在 Linux 上，启动器只能打开 Steam 安装的游戏。请现在自行打开这一份（作为非 Steam 游戏添加到 Steam，或用 Lutris、Wine 等）：{path}\n要使用模组，请加上 {opt} 打开",
     err_finish_first="请先结束会话。", restored="游戏已恢复为原始状态。",
     already_original="游戏已经是原始状态。", loading_art="正在从你的游戏副本中准备插图…（仅首次）",
     srv_local_on="本地服务器已启动。",
     opening="正在启动 CRIMESIGHT…", srv_stopped="服务器已停止。下次见！",
     host_upnp="服务器已开放。正在尝试打开路由器端口…（UPnP）", port_opened="已在路由器上打开端口 {port}。",
     port_failed="路由器不允许自动打开端口 {port}。请手动打开（将 TCP 转发到此电脑），或使用私有网络（Tailscale、ZeroTier 或 Radmin VPN）并告知该网络的 IP。",
     give_address="请把这个地址发给好友：{addr}   （同一家庭网络：{lan}）",
     host_closed="已停止向好友开放，服务器已停止。", checking="正在检查 {url}…",
     need_password="该服务器需要密码：请使用“自建服务器”。",
     record="你的战绩：{w}胜 {d}平 {l}负 · {p} 积分",
     sync_later="暂时无法下载你的新对战记录（{err}）。下次连接时会自动添加。",
     game_not_seen="没有检测到游戏启动；你也可以自己从 Steam 启动。",
     game_open="游戏正在运行。关闭游戏即可结束会话。",
     err_not_revival="该地址有响应，但不是 CRIMESIGHT Revival 服务器。",
     err_unreachable="无法连接到 {url}（{reason}）。服务器是否已开启、端口是否已打开？",
     err_password="该服务器的密码错误。", err_sync_rejected="服务器拒绝了同步（{code}）。",
     err_sync_failed="无法与 {url} 同步（{reason}）。",
     ev_start="对战开始", ev_win="{name} 获胜（+{pts} 积分）", ev_lose="{name} 失败（+{pts} 积分）",
     ev_draw="{name} 平局（+{pts} 积分）", ev_quit="{name} 离开了对战", ev_kill="目标已被杀害",
     ev_arrest="最终回合结束：杀手已被逮捕", ev_threat="出现了威胁",
     ev_gas="发生了燃气泄漏", ev_synced="资料已同步")

_add("zh-TW",
     progress_btn='我的進度', progress_title='我的進度', progress_desc='你的對戰、勝場和積分儲存在這台電腦上。你可以把它們帶到另一台電腦，或保留一份副本以免遺失。', export_btn='匯出到檔案', import_btn='匯入檔案', backup_label='自動備份', backup_off='已關閉', backup_pick='選擇資料夾', backup_remove='關閉', backup_hint='提示：選擇你的 OneDrive、Google 雲端硬碟或 Dropbox 資料夾。每次工作階段結束都會儲存一份副本，在另一台電腦上選擇同一個資料夾，進度會自動恢復。', close='關閉', exported='進度已儲存到 {path}', imported='完成：已新增 {n} 場新對戰。', import_nothing='該檔案中沒有你尚未擁有的對戰。', err_save_bad='該檔案不是 CRIMESIGHT Revival 進度檔案。', err_save_other='該檔案屬於另一個 Steam 帳號。', err_save_write='無法儲存檔案（{err}）。', backup_set='已開啟自動備份。', backup_removed='已關閉自動備份。', backup_restored='已從備份恢復進度：{n} 場新對戰。', backup_saved='進度已備份。', backup_failed='無法備份（{err}）。', err_backup_missing='找不到備份資料夾：{path}', reset_label='重設檔案', reset_btn='重設檔案…', reset_hint='從零開始：刪除你的所有對戰、戰績和教學進度，包括本機以及檔案同步到的所有地方。', reset_title='要重設你的檔案嗎？', reset_text='這將刪除一切：你的所有對戰、勝場、積分、行動積分和教學進度，以及本機上的對戰紀錄、伺服器紀錄和檔案備份。伺服器和好友的電腦會在下次與你同步時捨棄你的舊檔案。你自己匯出的進度檔案不會被刪除，但匯入它們也不會恢復任何內容。此操作無法復原。', reset_yes='全部重設', cancel='取消', reset_done='檔案已重設：一切從零開始。', reset_sync_failed='暫時無法連線到 {servers}：下次連線時會收到重設。', err_reset_busy='重設檔案前，請先關閉遊戲並結束工作階段。',
     updating='正在將啟動器更新至 {v} 版…', update_failed='無法更新（{err}），繼續使用目前版本。',
     loading="正在準備啟動器…",
     tagline="為已擁有遊戲的玩家架設的社群伺服器 · 不含任何 Konami 檔案",
     steam_account="Steam 帳號", no_steam="請開啟 Steam 並登入",
     wins="勝利", draws="平手", losses="落敗", points="點數",
     solo_title="單人遊玩", solo_desc="在你的電腦上與 AI 對戰。在房間中點擊 AI 旁的扳手即可更改其難度。",
     host_title="擔任主機", host_desc="向好友開放你的對戰。我會提供地址讓他們加入。",
     join_title="加入好友", join_desc="連線到好友的對戰。你的進度會一起帶過去。",
     server_title="自架伺服器", server_desc="加入他人架設的伺服器，如有密碼請輸入。",
     solo_hint="將在你的電腦上啟動伺服器並開啟遊戲。建立房間後，空位會由 AI 補上。點擊 AI 旁的扳手即可更改其難度。",
     play_btn="開始遊戲", port="連接埠",
     host_hint="我會嘗試自動開啟路由器的連接埠。如果好友無法進入，請手動開啟，或使用 Tailscale、ZeroTier 或 Radmin VPN。",
     host_btn="開放對戰", friend_addr="好友的地址", friend_ph="例如 83.45.120.7:18080", join_btn="加入",
     saved="已儲存", name="名稱", address="地址", server_ph="server.example.com:18080", password="密碼",
     save="儲存", delete="刪除", connect_btn="連線",
     session_running="工作階段進行中", copy="複製", stop_session="結束工作階段",
     game_path="遊戲：{path}", no_game="找不到 CRIMESIGHT：請選擇 CrimeSight.exe",
     change_folder="變更遊戲執行檔", restore_game="還原原版遊戲", bug_btn="回報問題", bug_q="將把啟動器和遊戲的紀錄以及你最近的重播打包成 zip 存到桌面，然後開啟 Discord 上 Revival 的問題回報頻道。請在那裡說明發生了什麼並附上 zip。紀錄中包含你的 Steam 名稱和你玩過的伺服器。", bug_yes="儲存並開啟 Discord",
     bug_saved="{name} 已存到桌面。請在 Discord 頻道中附上它並說明發生了什麼。", bug_failed="無法儲存問題回報（{err}）。",
     status_line="線上: {online} · 開放房間: {rooms} · 對戰中: {playing}", status_turn="輪到你了: {n}", status_down="無回應",
     revival_by="Revival 作者",
     copied="已複製地址。", server_saved="已儲存伺服器。",
     title_solo="單人對戰", title_host="已向好友開放", title_join="已連線到好友", title_server="已連線到伺服器",
     err_busy="已有工作階段在進行中。", err_no_game="請先選擇遊戲的執行檔。",
     err_no_steam="請開啟 Steam 並以擁有 CRIMESIGHT 的帳號登入。", err_no_address="請輸入地址。",
     stopping="正在結束工作階段…", err_unexpected="意外錯誤：{err}",
     err_bad_folder="該檔案似乎不是 CRIMESIGHT 的執行檔（CrimeSight.exe）。",
     open_it_yourself="在 Linux 上，啟動器只能開啟 Steam 安裝的遊戲。請現在自行開啟這一份（以非 Steam 遊戲加入 Steam，或用 Lutris、Wine 等）：{path}\n要使用模組，請加上 {opt} 開啟",
     err_finish_first="請先結束工作階段。", restored="遊戲已還原為原始狀態。",
     already_original="遊戲已經是原始狀態。", loading_art="正在從你的遊戲副本準備插圖…（僅限第一次）",
     srv_local_on="本機伺服器已啟動。",
     opening="正在啟動 CRIMESIGHT…", srv_stopped="伺服器已停止。下次見！",
     host_upnp="伺服器已開放。正在嘗試開啟路由器連接埠…（UPnP）", port_opened="已在路由器上開啟連接埠 {port}。",
     port_failed="路由器不允許自動開啟連接埠 {port}。請手動開啟（將 TCP 轉送到這台電腦），或使用私人網路（Tailscale、ZeroTier 或 Radmin VPN）並告知該網路的 IP。",
     give_address="請把這個地址告訴好友：{addr}   （同一家用網路：{lan}）",
     host_closed="已停止向好友開放，伺服器已停止。", checking="正在檢查 {url}…",
     need_password="該伺服器需要密碼：請使用「自架伺服器」。",
     record="你的戰績：{w}勝 {d}平 {l}敗 · {p} 點",
     sync_later="目前無法下載你的新對戰紀錄（{err}）。下次連線時會自動加入。",
     game_not_seen="沒有偵測到遊戲啟動；你也可以自己從 Steam 啟動。",
     game_open="遊戲正在執行。關閉遊戲即可結束工作階段。",
     err_not_revival="該地址有回應，但不是 CRIMESIGHT Revival 伺服器。",
     err_unreachable="無法連線到 {url}（{reason}）。伺服器是否已開啟、連接埠是否已開放？",
     err_password="該伺服器的密碼錯誤。", err_sync_rejected="伺服器拒絕了同步（{code}）。",
     err_sync_failed="無法與 {url} 同步（{reason}）。",
     ev_start="對戰開始", ev_win="{name} 獲勝（+{pts} 點）", ev_lose="{name} 落敗（+{pts} 點）",
     ev_draw="{name} 平手（+{pts} 點）", ev_quit="{name} 離開了對戰", ev_kill="目標已遭殺害",
     ev_arrest="最終回合結束：兇手已被逮捕", ev_threat="出現了威脅",
     ev_gas="發生了瓦斯外洩", ev_synced="個人資料已同步")

# --- appearance mods (new stamps and avatars) ------------------------------------------
_MODS = {
    "en": dict(
        mods_btn="Mods", mods_title="Mods",
        mods_desc="Add your own stamps and avatars. The game's own ones don't change. Images of any size work.",
        mods_how_stamps="Put your stamp images (PNG, JPG…) in the “stamps” folder inside the mods folder.", mods_how_avatars="Put your avatar images (PNG, JPG…) in the “avatars” folder inside the mods folder.",
        cursor_none="No custom cursor", cursor_desc_on="{size} · appears when you open the game from the launcher, or within a few seconds if it's already open.", cursor_extra="{extra} extra cursor(s).", cursor_desc_none="Choose an image to use as the game's cursor. A transparent PNG works best. Only you can see it.", cursor_need_bep="Needs hot reload (BepInEx).", cursor_hot_tip="Click point: tip (arrow)", cursor_hot_center="Click point: centre (crosshair)", cursor_hot_custom="Click point: custom", cursor_pick="Choose image…", cursor_folder="Open cursor folder", cursor_enable="Turn on", cursor_disable="Turn off", cursor_bad_image="That image can't be read ({err}).", mods_cursor="Cursor", mods_open="Open mods folder", mods_reload="Reload", mods_empty="Your mods folder is empty.",
        mods_count="{stamps} {stamps:stamp|stamps} · {avatars} {avatars:avatar|avatars}", mods_on="On", mods_off="Off", mods_by="by {author}",
        mods_bad_images="{n} {n:image|images} couldn't be read",
        mods_removed="Mods removed from the game.", mods_failed="Couldn't install the mods ({err}).",
        mods_download_failed="Couldn't download the room's mods ({err}).",
        mods_downloading="Downloading mods from the server… ({mb} MB)",
        mods_confirm_title="This room uses mods",
        mods_confirm_yes="Download and join", mods_confirm_no="Don't join"),
    "es": dict(
        mods_btn="Mods", mods_title="Mods",
        mods_desc="Añade tus propios stickers y avatares. Los del juego no cambian. Sirven imágenes de cualquier tamaño.",
        mods_how_stamps="Pon las imágenes de tus stickers (PNG, JPG…) en la carpeta “stamps” de la carpeta de mods.", mods_how_avatars="Pon las imágenes de tus avatares (PNG, JPG…) en la carpeta “avatars” de la carpeta de mods.",
        cursor_none="Sin cursor propio", cursor_desc_on="{size} · aparece al abrir el juego desde el lanzador, o en unos segundos si ya está abierto.", cursor_extra="{extra} cursor(es) extra.", cursor_desc_none="Elige una imagen para usarla como cursor del juego. Lo mejor es un PNG transparente. Solo lo ves tú.", cursor_need_bep="Necesita la recarga en caliente (BepInEx).", cursor_hot_tip="Clic: punta (flecha)", cursor_hot_center="Clic: centro (mira)", cursor_hot_custom="Clic: personalizado", cursor_pick="Elegir imagen…", cursor_folder="Abrir carpeta del cursor", cursor_enable="Activar", cursor_disable="Desactivar", cursor_bad_image="No se puede leer esa imagen ({err}).", mods_cursor="Cursor", mods_open="Abrir carpeta de mods", mods_reload="Recargar", mods_empty="Tu carpeta de mods está vacía.",
        mods_count="{stamps} {stamps:sticker|stickers} · {avatars} {avatars:avatar|avatares}", mods_on="Activado", mods_off="Desactivado",
        mods_by="de {author}", mods_bad_images="{n} {n:imagen no se ha|imágenes no se han} podido leer",
        mods_removed="Mods quitados del juego.", mods_failed="No se pudieron instalar los mods ({err}).",
        mods_download_failed="No se pudieron descargar los mods de la sala ({err}).",
        mods_downloading="Descargando mods del servidor… ({mb} MB)",
        mods_confirm_title="Esta sala usa mods",
        mods_confirm_yes="Descargar y unirme", mods_confirm_no="No unirme"),
    "fr": dict(
        mods_btn="Mods", mods_title="Mods",
        mods_desc="Ajoutez vos propres stickers et avatars. Ceux du jeu ne changent pas. Toutes les tailles d'image conviennent.",
        mods_how_stamps="Mettez les images de vos stickers (PNG, JPG…) dans le dossier « stamps » du dossier des mods.", mods_how_avatars="Mettez les images de vos avatars (PNG, JPG…) dans le dossier « avatars » du dossier des mods.",
        cursor_none="Pas de curseur perso", cursor_desc_on="{size} · apparaît quand vous ouvrez le jeu depuis le lanceur, ou en quelques secondes s'il est déjà ouvert.", cursor_extra="{extra} curseur(s) en plus.", cursor_desc_none="Choisissez une image comme curseur du jeu. Un PNG transparent est idéal. Vous seul le voyez.", cursor_need_bep="Nécessite le rechargement à chaud (BepInEx).", cursor_hot_tip="Clic : pointe (flèche)", cursor_hot_center="Clic : centre (viseur)", cursor_hot_custom="Clic : personnalisé", cursor_pick="Choisir une image…", cursor_folder="Ouvrir le dossier du curseur", cursor_enable="Activer", cursor_disable="Désactiver", cursor_bad_image="Impossible de lire cette image ({err}).", mods_cursor="Curseur", mods_open="Ouvrir le dossier des mods", mods_reload="Actualiser", mods_empty="Votre dossier des mods est vide.",
        mods_count="{stamps} {stamps:sticker|stickers} · {avatars} {avatars:avatar|avatars}", mods_on="Activé", mods_off="Désactivé",
        mods_by="par {author}", mods_bad_images="{n} {n:image n'a pas pu être lue|images n'ont pas pu être lues}",
        mods_removed="Mods retirés du jeu.", mods_failed="Impossible d'installer les mods ({err}).",
        mods_download_failed="Impossible de télécharger les mods du salon ({err}).",
        mods_downloading="Téléchargement des mods depuis le serveur… ({mb} Mo)",
        mods_confirm_title="Ce salon utilise des mods",
        mods_confirm_yes="Télécharger et rejoindre", mods_confirm_no="Ne pas rejoindre"),
    "it": dict(
        mods_btn="Mod", mods_title="Mod",
        mods_desc="Aggiungi i tuoi sticker e avatar. Quelli del gioco non cambiano. Vanno bene immagini di qualsiasi dimensione.",
        mods_how_stamps="Metti le immagini dei tuoi sticker (PNG, JPG…) nella cartella “stamps” della cartella dei mod.", mods_how_avatars="Metti le immagini dei tuoi avatar (PNG, JPG…) nella cartella “avatars” della cartella dei mod.",
        cursor_none="Nessun cursore personalizzato", cursor_desc_on="{size} · compare quando apri il gioco dal launcher, o in pochi secondi se è già aperto.", cursor_extra="{extra} cursore/i extra.", cursor_desc_none="Scegli un'immagine da usare come cursore del gioco. L'ideale è un PNG trasparente. Lo vedi solo tu.", cursor_need_bep="Serve la ricarica a caldo (BepInEx).", cursor_hot_tip="Clic: punta (freccia)", cursor_hot_center="Clic: centro (mirino)", cursor_hot_custom="Clic: personalizzato", cursor_pick="Scegli immagine…", cursor_folder="Apri cartella del cursore", cursor_enable="Attiva", cursor_disable="Disattiva", cursor_bad_image="Impossibile leggere l'immagine ({err}).", mods_cursor="Cursore", mods_open="Apri cartella dei mod", mods_reload="Ricarica", mods_empty="La tua cartella dei mod è vuota.",
        mods_count="{stamps} sticker · {avatars} avatar", mods_on="Attivo", mods_off="Disattivato",
        mods_by="di {author}", mods_bad_images="{n} {n:immagine non è leggibile|immagini non sono leggibili}",
        mods_removed="Mod rimossi dal gioco.", mods_failed="Impossibile installare i mod ({err}).",
        mods_download_failed="Impossibile scaricare i mod della stanza ({err}).",
        mods_downloading="Download dei mod dal server… ({mb} MB)",
        mods_confirm_title="Questa stanza usa dei mod",
        mods_confirm_yes="Scarica ed entra", mods_confirm_no="Non entrare"),
    "de": dict(
        mods_btn="Mods", mods_title="Mods",
        mods_desc="Füge eigene Sticker und Avatare hinzu. Die des Spiels ändern sich nicht. Bilder jeder Größe funktionieren.",
        mods_how_stamps="Lege deine Sticker-Bilder (PNG, JPG…) in den Ordner „stamps“ im Mod-Ordner.", mods_how_avatars="Lege deine Avatar-Bilder (PNG, JPG…) in den Ordner „avatars“ im Mod-Ordner.",
        cursor_none="Kein eigener Cursor", cursor_desc_on="{size} · erscheint, wenn du das Spiel über den Launcher öffnest, oder nach wenigen Sekunden, wenn es schon läuft.", cursor_extra="{extra} weitere Cursor.", cursor_desc_none="Wähle ein Bild als Cursor des Spiels. Am besten ein transparentes PNG. Nur du siehst ihn.", cursor_need_bep="Braucht Hot Reload (BepInEx).", cursor_hot_tip="Klick: Spitze (Pfeil)", cursor_hot_center="Klick: Mitte (Fadenkreuz)", cursor_hot_custom="Klick: eigener", cursor_pick="Bild wählen…", cursor_folder="Cursor-Ordner öffnen", cursor_enable="Einschalten", cursor_disable="Ausschalten", cursor_bad_image="Das Bild kann nicht gelesen werden ({err}).", mods_cursor="Cursor", mods_open="Mod-Ordner öffnen", mods_reload="Neu laden", mods_empty="Dein Mod-Ordner ist leer.",
        mods_count="{stamps} Sticker · {avatars} {avatars:Avatar|Avatare}", mods_on="An", mods_off="Aus",
        mods_by="von {author}", mods_bad_images="{n} {n:Bild konnte|Bilder konnten} nicht gelesen werden",
        mods_removed="Mods aus dem Spiel entfernt.", mods_failed="Die Mods konnten nicht installiert werden ({err}).",
        mods_download_failed="Die Mods des Raums konnten nicht heruntergeladen werden ({err}).",
        mods_downloading="Lade Mods vom Server herunter… ({mb} MB)",
        mods_confirm_title="Dieser Raum nutzt Mods",
        mods_confirm_yes="Herunterladen und beitreten", mods_confirm_no="Nicht beitreten"),
    "pt": dict(
        mods_btn="Mods", mods_title="Mods",
        mods_desc="Adicione seus próprios emojis e avatares. Os do jogo não mudam. Servem imagens de qualquer tamanho.",
        mods_how_stamps="Coloque as imagens dos seus emojis (PNG, JPG…) na pasta “stamps” da pasta de mods.", mods_how_avatars="Coloque as imagens dos seus avatares (PNG, JPG…) na pasta “avatars” da pasta de mods.",
        cursor_none="Sem cursor próprio", cursor_desc_on="{size} · aparece ao abrir o jogo pelo launcher, ou em alguns segundos se ele já estiver aberto.", cursor_extra="{extra} cursor(es) extra.", cursor_desc_none="Escolha uma imagem para usar como cursor do jogo. O ideal é um PNG transparente. Só você vê.", cursor_need_bep="Precisa da recarga instantânea (BepInEx).", cursor_hot_tip="Clique: ponta (seta)", cursor_hot_center="Clique: centro (mira)", cursor_hot_custom="Clique: personalizado", cursor_pick="Escolher imagem…", cursor_folder="Abrir pasta do cursor", cursor_enable="Ativar", cursor_disable="Desativar", cursor_bad_image="Não foi possível ler a imagem ({err}).", mods_cursor="Cursor", mods_open="Abrir pasta de mods", mods_reload="Recarregar", mods_empty="Sua pasta de mods está vazia.",
        mods_count="{stamps} {stamps:emoji|emojis} · {avatars} {avatars:avatar|avatares}", mods_on="Ativado", mods_off="Desativado",
        mods_by="de {author}", mods_bad_images="{n} {n:imagem não pôde ser lida|imagens não puderam ser lidas}",
        mods_removed="Mods removidos do jogo.", mods_failed="Não foi possível instalar os mods ({err}).",
        mods_download_failed="Não foi possível baixar os mods da sala ({err}).",
        mods_downloading="Baixando mods do servidor… ({mb} MB)",
        mods_confirm_title="Esta sala usa mods",
        mods_confirm_yes="Baixar e entrar", mods_confirm_no="Não entrar"),
    "ru": dict(
        mods_btn="Моды", mods_title="Моды",
        mods_desc="Добавляйте свои шаблоны и аватары. Игровые не меняются. Подойдут картинки любого размера.",
        mods_how_stamps="Положите картинки шаблонов (PNG, JPG…) в папку «stamps» в папке модов.", mods_how_avatars="Положите картинки аватаров (PNG, JPG…) в папку «avatars» в папке модов.",
        cursor_none="Свой курсор не задан", cursor_desc_on="{size} · появляется при запуске игры из лаунчера или через несколько секунд, если она уже открыта.", cursor_extra="Доп. курсоров: {extra}.", cursor_desc_none="Выберите картинку для курсора игры. Лучше всего прозрачный PNG. Видите его только вы.", cursor_need_bep="Нужна горячая перезагрузка (BepInEx).", cursor_hot_tip="Клик: кончик (стрелка)", cursor_hot_center="Клик: центр (прицел)", cursor_hot_custom="Клик: свой", cursor_pick="Выбрать картинку…", cursor_folder="Открыть папку курсора", cursor_enable="Включить", cursor_disable="Выключить", cursor_bad_image="Не удаётся прочитать картинку ({err}).", mods_cursor="Курсор", mods_open="Открыть папку модов", mods_reload="Обновить", mods_empty="Папка модов пуста.",
        mods_count="Шаблоны: {stamps} · аватары: {avatars}", mods_on="Вкл.", mods_off="Выкл.",
        mods_by="автор: {author}", mods_bad_images="Не удалось прочитать изображений: {n}",
        mods_removed="Моды удалены из игры.", mods_failed="Не удалось установить моды ({err}).",
        mods_download_failed="Не удалось скачать моды комнаты ({err}).",
        mods_downloading="Загрузка модов с сервера… ({mb} МБ)",
        mods_confirm_title="В этой комнате есть моды",
        mods_confirm_yes="Скачать и войти", mods_confirm_no="Не входить"),
    "ja": dict(
        mods_btn="MOD", mods_title="MOD",
        mods_desc="自分のスタンプやアバターを追加できます。ゲームのものは変わりません。画像のサイズは自由です。",
        mods_how_stamps="スタンプの画像（PNG、JPGなど）をMODフォルダーの中の「stamps」フォルダーに入れてください。", mods_how_avatars="アバターの画像（PNG、JPGなど）をMODフォルダーの中の「avatars」フォルダーに入れてください。",
        cursor_none="カスタムカーソルなし", cursor_desc_on="{size} · ランチャーからゲームを開くと表示されます（起動中なら数秒で反映）。", cursor_extra="追加カーソル：{extra}", cursor_desc_none="ゲームのカーソルにする画像を選びます。透過PNGがおすすめです。自分にだけ表示されます。", cursor_need_bep="ホットリロード（BepInEx）が必要です。", cursor_hot_tip="クリック位置：先端（矢印）", cursor_hot_center="クリック位置：中央（照準）", cursor_hot_custom="クリック位置：カスタム", cursor_pick="画像を選ぶ…", cursor_folder="カーソルフォルダーを開く", cursor_enable="オンにする", cursor_disable="オフにする", cursor_bad_image="画像を読み込めません（{err}）。", mods_cursor="カーソル", mods_open="MODフォルダーを開く", mods_reload="再読み込み", mods_empty="MODフォルダーは空です。",
        mods_count="スタンプ {stamps} · アバター {avatars}", mods_on="オン", mods_off="オフ",
        mods_by="作者：{author}", mods_bad_images="{n} 枚の画像を読み込めませんでした",
        mods_removed="ゲームからMODを外しました。", mods_failed="MODをインストールできませんでした（{err}）。",
        mods_download_failed="ルームのMODをダウンロードできませんでした（{err}）。",
        mods_downloading="サーバーからMODをダウンロード中…（{mb} MB）",
        mods_confirm_title="このルームはMODを使用しています",
        mods_confirm_yes="ダウンロードして参加", mods_confirm_no="参加しない"),
    "ko": dict(
        mods_btn="모드", mods_title="모드",
        mods_desc="나만의 스탬프와 아바타를 추가하세요. 게임의 것은 바뀌지 않습니다. 이미지 크기는 상관없습니다.",
        mods_how_stamps="스탬프 이미지(PNG, JPG 등)를 모드 폴더 안의 “stamps” 폴더에 넣으세요.", mods_how_avatars="아바타 이미지(PNG, JPG 등)를 모드 폴더 안의 “avatars” 폴더에 넣으세요.",
        cursor_none="사용자 커서 없음", cursor_desc_on="{size} · 런처에서 게임을 열면 나타납니다(이미 열려 있으면 몇 초 안에).", cursor_extra="추가 커서 {extra}개.", cursor_desc_none="게임 커서로 쓸 이미지를 고르세요. 투명 PNG가 가장 좋습니다. 나만 보입니다.", cursor_need_bep="실시간 반영(BepInEx) 기능이 필요합니다.", cursor_hot_tip="클릭: 끝(화살표)", cursor_hot_center="클릭: 가운데(조준)", cursor_hot_custom="클릭: 사용자 지정", cursor_pick="이미지 선택…", cursor_folder="커서 폴더 열기", cursor_enable="켜기", cursor_disable="끄기", cursor_bad_image="이미지를 읽을 수 없습니다 ({err}).", mods_cursor="커서", mods_open="모드 폴더 열기", mods_reload="새로고침", mods_empty="모드 폴더가 비어 있습니다.",
        mods_count="스탬프 {stamps} · 아바타 {avatars}", mods_on="켜짐", mods_off="꺼짐",
        mods_by="제작: {author}", mods_bad_images="이미지 {n}개를 읽지 못했습니다",
        mods_removed="게임에서 모드를 제거했습니다.", mods_failed="모드를 설치하지 못했습니다 ({err}).",
        mods_download_failed="방의 모드를 내려받지 못했습니다 ({err}).",
        mods_downloading="서버에서 모드를 내려받는 중… ({mb} MB)",
        mods_confirm_title="이 방은 모드를 사용합니다",
        mods_confirm_yes="내려받고 참가", mods_confirm_no="참가 안 함"),
    "zh-CN": dict(
        mods_btn="模组", mods_title="模组",
        mods_desc="添加你自己的表情和头像。游戏原有的不会改变。任何尺寸的图片都可以。",
        mods_how_stamps="把表情图片（PNG、JPG 等）放进模组文件夹里的“stamps”文件夹。", mods_how_avatars="把头像图片（PNG、JPG 等）放进模组文件夹里的“avatars”文件夹。",
        cursor_none="未设置自定义光标", cursor_desc_on="{size} · 从启动器打开游戏时出现；如果游戏已打开，几秒内出现。", cursor_extra="额外光标：{extra} 个。", cursor_desc_none="选择一张图片作为游戏光标。最好用透明 PNG。只有你能看到。", cursor_need_bep="需要热重载（BepInEx）。", cursor_hot_tip="点击点：尖端（箭头）", cursor_hot_center="点击点：中心（准星）", cursor_hot_custom="点击点：自定义", cursor_pick="选择图片…", cursor_folder="打开光标文件夹", cursor_enable="开启", cursor_disable="关闭", cursor_bad_image="无法读取该图片（{err}）。", mods_cursor="光标", mods_open="打开模组文件夹", mods_reload="重新加载", mods_empty="你的模组文件夹是空的。",
        mods_count="表情 {stamps} · 头像 {avatars}", mods_on="已启用", mods_off="已停用",
        mods_by="作者：{author}", mods_bad_images="有 {n} 张图片无法读取",
        mods_removed="已从游戏中移除模组。", mods_failed="无法安装模组（{err}）。",
        mods_download_failed="无法下载房间的模组（{err}）。",
        mods_downloading="正在从服务器下载模组…（{mb} MB）",
        mods_confirm_title="这个房间使用了模组",
        mods_confirm_yes="下载并加入", mods_confirm_no="不加入"),
    "zh-TW": dict(
        mods_btn="模組", mods_title="模組",
        mods_desc="加入你自己的貼圖和頭像。遊戲原有的不會改變。任何尺寸的圖片都可以。",
        mods_how_stamps="把貼圖圖片（PNG、JPG 等）放進模組資料夾裡的「stamps」資料夾。", mods_how_avatars="把頭像圖片（PNG、JPG 等）放進模組資料夾裡的「avatars」資料夾。",
        cursor_none="未設定自訂游標", cursor_desc_on="{size} · 從啟動器開啟遊戲時出現；如果遊戲已開啟，幾秒內出現。", cursor_extra="額外游標：{extra} 個。", cursor_desc_none="選擇一張圖片作為遊戲游標。最好用透明 PNG。只有你看得到。", cursor_need_bep="需要熱重載（BepInEx）。", cursor_hot_tip="點擊點：尖端（箭頭）", cursor_hot_center="點擊點：中心（準星）", cursor_hot_custom="點擊點：自訂", cursor_pick="選擇圖片…", cursor_folder="開啟游標資料夾", cursor_enable="開啟", cursor_disable="關閉", cursor_bad_image="無法讀取該圖片（{err}）。", mods_cursor="游標", mods_open="開啟模組資料夾", mods_reload="重新載入", mods_empty="你的模組資料夾是空的。",
        mods_count="貼圖 {stamps} · 頭像 {avatars}", mods_on="已啟用", mods_off="已停用",
        mods_by="作者：{author}", mods_bad_images="有 {n} 張圖片無法讀取",
        mods_removed="已從遊戲中移除模組。", mods_failed="無法安裝模組（{err}）。",
        mods_download_failed="無法下載房間的模組（{err}）。",
        mods_downloading="正在從伺服器下載模組…（{mb} MB）",
        mods_confirm_title="這個房間使用了模組",
        mods_confirm_yes="下載並加入", mods_confirm_no="不加入"),
}
for _l, _d in _MODS.items():
    S[_l].update(_d)
_ROOT = {"en": "Mods", "es": "Mods", "fr": "Mods", "it": "Mod",
         "de": "Mods", "pt": "Mods", "ru": "Моды", "ja": "MOD",
         "ko": "모드", "zh-CN": "模组", "zh-TW": "模組"}
for _l, _v in _ROOT.items():
    S[_l]["mods_root"] = _v

_TEXT_HINT = {
    "en": "Your stamps have no message at first. Press “Messages” to add one. To change their order, start the file names with a number (01_).",
    "es": "Al principio tus stickers no tienen mensaje. Pulsa “Mensajes” para ponerles uno. Para cambiar el orden, empieza el nombre de los archivos con un número (01_).",
    "fr": "Au départ, vos stickers n'ont pas de message. Cliquez sur « Messages » pour en ajouter un. Pour changer leur ordre, commencez le nom des fichiers par un numéro (01_).",
    "it": "All'inizio i tuoi sticker non hanno un messaggio. Premi “Messaggi” per aggiungerlo. Per cambiare l'ordine, inizia il nome dei file con un numero (01_).",
    "de": "Deine Sticker haben zuerst keine Nachricht. Über „Nachrichten“ gibst du ihnen eine. Für eine andere Reihenfolge beginne die Dateinamen mit einer Zahl (01_).",
    "pt": "No início, seus emojis não têm mensagem. Clique em “Mensagens” para dar uma a eles. Para mudar a ordem, comece o nome dos arquivos com um número (01_).",
    "ru": "Сначала у ваших шаблонов нет сообщения. Нажмите «Сообщения», чтобы его добавить. Чтобы изменить порядок, начните имена файлов с числа (01_).",
    "ja": "最初、自分のスタンプにはメッセージがありません。「メッセージ」を押すと付けられます。並び順を変えるには、ファイル名の先頭に番号（01_）を付けてください。",
    "ko": "처음에는 내 스탬프에 메시지가 없습니다. “메시지”를 눌러 추가하세요. 순서를 바꾸려면 파일 이름을 숫자(01_)로 시작하세요.",
    "zh-CN": "你的表情一开始没有消息。点击“消息”即可添加。想改变顺序，就在文件名开头加数字（01_）。",
    "zh-TW": "你的貼圖一開始沒有訊息。點選「訊息」即可加入。想改變順序，就在檔名開頭加數字（01_）。",
}
for _l, _v in _TEXT_HINT.items():
    S[_l]["mods_text_hint"] = _v

# --- hot reload with BepInEx (on by default: the launcher installs it by itself)
# -----------------------------------------------
_BEP = {
    "en": dict(bep_title="Hot reload", bep_desc="Needed for all mods, and shows their changes without restarting the game. It uses BepInEx, a mod loader that the launcher downloads for you (34 MB). You can remove it at any time.",
               bep_status_off="Off", bep_status_on="On", bep_status_first="On · the game will take about a minute to start next time (first time only)",
               bep_enable="Turn on", bep_disable="Remove BepInEx", bep_installing="Downloading BepInEx… {pct}%", bep_installed="Hot reload turned on.",
               bep_removed="BepInEx removed: the game is back to normal.", bep_download_failed="Couldn't download BepInEx ({err}).",
               bep_no_plugin="This launcher doesn't include the mods plugin.", bep_busy="Close the game first.",
               mods_live_restart="A match keeps the mods it started with. A room with other players keeps them until you leave it.",
               mods_locked_room="Your mod changes will show once you leave the room.",
               mods_locked_match="Your mod changes will show once the match ends.",
               mods_off_bep="The mods won't show in the game: turn on hot reload (BepInEx) in Mods."),
    "es": dict(bep_title="Recarga en caliente", bep_desc="Hace falta para todos los mods, y muestra sus cambios sin reiniciar el juego. Usa BepInEx, un cargador de mods que el lanzador descarga por ti (34 MB). Puedes quitarlo cuando quieras.",
               bep_status_off="Desactivada", bep_status_on="Activada", bep_status_first="Activada · el próximo arranque del juego tarda un minuto (solo la primera vez)",
               bep_enable="Activar", bep_disable="Quitar BepInEx", bep_installing="Descargando BepInEx… {pct}%", bep_installed="Recarga en caliente activada.",
               bep_removed="BepInEx quitado: el juego vuelve a estar como siempre.", bep_download_failed="No se pudo descargar BepInEx ({err}).",
               bep_no_plugin="Este lanzador no trae el plugin de mods.", bep_busy="Cierra antes el juego.",
               mods_live_restart="Una partida mantiene los mods con los que empezó. Una sala con otros jugadores los mantiene hasta que salgas de ella.",
               mods_locked_room="Los cambios en tus mods se verán cuando salgas de la sala.",
               mods_locked_match="Los cambios en tus mods se verán cuando termine la partida.",
               mods_off_bep="Los mods no se verán en el juego: activa la recarga en caliente (BepInEx) en Mods."),
    "fr": dict(bep_title="Rechargement à chaud", bep_desc="Nécessaire pour tous les mods, et affiche leurs changements sans redémarrer le jeu. Il utilise BepInEx, un chargeur de mods que le lanceur télécharge pour vous (34 Mo). Vous pouvez le retirer à tout moment.",
               bep_status_off="Désactivé", bep_status_on="Activé", bep_status_first="Activé · le prochain lancement du jeu prend environ une minute (la première fois seulement)",
               bep_enable="Activer", bep_disable="Retirer BepInEx", bep_installing="Téléchargement de BepInEx… {pct}%", bep_installed="Rechargement à chaud activé.",
               bep_removed="BepInEx retiré : le jeu est revenu à la normale.", bep_download_failed="Impossible de télécharger BepInEx ({err}).",
               bep_no_plugin="Ce lanceur n'inclut pas le plugin des mods.", bep_busy="Fermez d'abord le jeu.",
               mods_live_restart="Une partie garde les mods avec lesquels elle a commencé. Un salon avec d'autres joueurs les garde jusqu'à ce que vous le quittiez.",
               mods_locked_room="Les changements de vos mods apparaîtront quand vous quitterez le salon.",
               mods_locked_match="Les changements de vos mods apparaîtront à la fin de la partie.",
               mods_off_bep="Les mods n'apparaîtront pas dans le jeu : activez le rechargement à chaud (BepInEx) dans Mods."),
    "it": dict(bep_title="Ricarica a caldo", bep_desc="Serve per tutti i mod e mostra le loro modifiche senza riavviare il gioco. Usa BepInEx, un caricatore di mod che il launcher scarica per te (34 MB). Puoi rimuoverlo quando vuoi.",
               bep_status_off="Disattivata", bep_status_on="Attiva", bep_status_first="Attiva · il prossimo avvio del gioco richiede circa un minuto (solo la prima volta)",
               bep_enable="Attiva", bep_disable="Rimuovi BepInEx", bep_installing="Download di BepInEx… {pct}%", bep_installed="Ricarica a caldo attivata.",
               bep_removed="BepInEx rimosso: il gioco è tornato come prima.", bep_download_failed="Impossibile scaricare BepInEx ({err}).",
               bep_no_plugin="Questo launcher non include il plugin dei mod.", bep_busy="Chiudi prima il gioco.",
               mods_live_restart="Una partita mantiene i mod con cui è iniziata. Una stanza con altri giocatori li mantiene finché non ne esci.",
               mods_locked_room="Le modifiche ai tuoi mod si vedranno quando uscirai dalla stanza.",
               mods_locked_match="Le modifiche ai tuoi mod si vedranno a fine partita.",
               mods_off_bep="I mod non si vedranno nel gioco: attiva la ricarica a caldo (BepInEx) in Mod."),
    "de": dict(bep_title="Hot Reload", bep_desc="Nötig für alle Mods und zeigt ihre Änderungen ohne Neustart des Spiels. Es nutzt BepInEx, einen Mod-Loader, den der Launcher für dich herunterlädt (34 MB). Du kannst ihn jederzeit entfernen.",
               bep_status_off="Aus", bep_status_on="An", bep_status_first="An · der nächste Spielstart dauert etwa eine Minute (nur beim ersten Mal)",
               bep_enable="Aktivieren", bep_disable="BepInEx entfernen", bep_installing="BepInEx wird heruntergeladen… {pct}%", bep_installed="Hot Reload aktiviert.",
               bep_removed="BepInEx entfernt: Das Spiel ist wieder wie vorher.", bep_download_failed="BepInEx konnte nicht heruntergeladen werden ({err}).",
               bep_no_plugin="Dieser Launcher enthält das Mod-Plugin nicht.", bep_busy="Schließe zuerst das Spiel.",
               mods_live_restart="Ein Spiel behält die Mods, mit denen es begonnen hat. Ein Raum mit anderen Spielern behält sie, bis du ihn verlässt.",
               mods_locked_room="Änderungen an deinen Mods erscheinen, sobald du den Raum verlässt.",
               mods_locked_match="Änderungen an deinen Mods erscheinen, sobald das Spiel endet.",
               mods_off_bep="Die Mods erscheinen nicht im Spiel: Aktiviere Hot Reload (BepInEx) unter Mods."),
    "pt": dict(bep_title="Recarga instantânea", bep_desc="Necessária para todos os mods, e mostra as mudanças deles sem reiniciar o jogo. Usa o BepInEx, um carregador de mods que o launcher baixa para você (34 MB). Você pode removê-lo quando quiser.",
               bep_status_off="Desativada", bep_status_on="Ativada", bep_status_first="Ativada · a próxima abertura do jogo leva cerca de um minuto (só na primeira vez)",
               bep_enable="Ativar", bep_disable="Remover BepInEx", bep_installing="Baixando o BepInEx… {pct}%", bep_installed="Recarga instantânea ativada.",
               bep_removed="BepInEx removido: o jogo voltou ao normal.", bep_download_failed="Não foi possível baixar o BepInEx ({err}).",
               bep_no_plugin="Este launcher não inclui o plugin de mods.", bep_busy="Feche o jogo primeiro.",
               mods_live_restart="Uma partida mantém os mods com que começou. Uma sala com outros jogadores os mantém até você sair dela.",
               mods_locked_room="As mudanças nos seus mods aparecerão quando você sair da sala.",
               mods_locked_match="As mudanças nos seus mods aparecerão quando a partida terminar.",
               mods_off_bep="Os mods não aparecerão no jogo: ative a recarga instantânea (BepInEx) em Mods."),
    "ru": dict(bep_title="Горячая перезагрузка", bep_desc="Нужна для всех модов и показывает их изменения без перезапуска игры. Использует BepInEx — загрузчик модов, который лаунчер скачает сам (34 МБ). Удалить его можно в любой момент.",
               bep_status_off="Выкл.", bep_status_on="Вкл.", bep_status_first="Вкл. · следующий запуск игры займёт около минуты (только в первый раз)",
               bep_enable="Включить", bep_disable="Удалить BepInEx", bep_installing="Скачивание BepInEx… {pct}%", bep_installed="Горячая перезагрузка включена.",
               bep_removed="BepInEx удалён: игра снова как обычно.", bep_download_failed="Не удалось скачать BepInEx ({err}).",
               bep_no_plugin="В этом лаунчере нет плагина модов.", bep_busy="Сначала закройте игру.",
               mods_live_restart="Партия сохраняет моды, с которыми началась. Комната с другими игроками сохраняет их, пока вы из неё не выйдете.",
               mods_locked_room="Изменения ваших модов появятся, когда вы выйдете из комнаты.",
               mods_locked_match="Изменения ваших модов появятся, когда партия закончится.",
               mods_off_bep="Моды не появятся в игре: включите горячую перезагрузку (BepInEx) в разделе «Моды»."),
    "ja": dict(bep_title="ホットリロード", bep_desc="すべてのMODに必要で、ゲームを再起動せずに変更を反映します。BepInExというMODローダーを使います。ランチャーが自動でダウンロードします（34 MB）。いつでも削除できます。",
               bep_status_off="オフ", bep_status_on="オン", bep_status_first="オン · 次回のゲーム起動は1分ほどかかります（初回のみ）",
               bep_enable="オンにする", bep_disable="BepInExを削除", bep_installing="BepInExをダウンロード中… {pct}%", bep_installed="ホットリロードをオンにしました。",
               bep_removed="BepInExを削除しました。ゲームは元どおりです。", bep_download_failed="BepInExをダウンロードできませんでした（{err}）。",
               bep_no_plugin="このランチャーにはMODプラグインが含まれていません。", bep_busy="先にゲームを閉じてください。",
               mods_live_restart="対戦中は、開始時のMODがそのまま使われます。他のプレイヤーがいるルームでは、退出するまで変わりません。",
               mods_locked_room="MODの変更は、ルームを出ると反映されます。",
               mods_locked_match="MODの変更は、対戦が終わると反映されます。",
               mods_off_bep="MODはゲームに表示されません。「MOD」でホットリロード（BepInEx）をオンにしてください。"),
    "ko": dict(bep_title="실시간 반영", bep_desc="모든 모드에 필요하며, 게임을 다시 시작하지 않아도 변경 사항을 보여 줍니다. BepInEx라는 모드 로더를 사용하며, 런처가 대신 내려받습니다(34 MB). 언제든지 제거할 수 있습니다.",
               bep_status_off="꺼짐", bep_status_on="켜짐", bep_status_first="켜짐 · 다음 게임 실행은 1분 정도 걸립니다(처음 한 번만)",
               bep_enable="켜기", bep_disable="BepInEx 제거", bep_installing="BepInEx 내려받는 중… {pct}%", bep_installed="실시간 반영을 켰습니다.",
               bep_removed="BepInEx를 제거했습니다. 게임이 원래대로 돌아왔습니다.", bep_download_failed="BepInEx를 내려받지 못했습니다 ({err}).",
               bep_no_plugin="이 런처에는 모드 플러그인이 없습니다.", bep_busy="먼저 게임을 닫으세요.",
               mods_live_restart="게임은 시작할 때의 모드를 그대로 유지합니다. 다른 플레이어가 있는 방은 나갈 때까지 유지합니다.",
               mods_locked_room="모드 변경 사항은 방을 나가면 나타납니다.",
               mods_locked_match="모드 변경 사항은 게임이 끝나면 나타납니다.",
               mods_off_bep="모드가 게임에 나타나지 않습니다: '모드'에서 실시간 반영(BepInEx)을 켜세요."),
    "zh-CN": dict(bep_title="热重载", bep_desc="所有模组都需要它，并且无需重启游戏即可看到更改。它使用模组加载器 BepInEx，启动器会自动下载（34 MB）。可随时移除。",
               bep_status_off="未开启", bep_status_on="已开启", bep_status_first="已开启 · 下次启动游戏大约需要一分钟（仅第一次）",
               bep_enable="开启", bep_disable="移除 BepInEx", bep_installing="正在下载 BepInEx… {pct}%", bep_installed="已开启热重载。",
               bep_removed="已移除 BepInEx：游戏恢复原样。", bep_download_failed="无法下载 BepInEx（{err}）。",
               bep_no_plugin="此启动器未包含模组插件。", bep_busy="请先关闭游戏。",
               mods_live_restart="对战会一直使用开始时的模组。有其他玩家的房间会保持不变，直到你离开。",
               mods_locked_room="模组的更改会在你离开房间后显示。",
               mods_locked_match="模组的更改会在对战结束后显示。",
               mods_off_bep="模组不会在游戏中显示：请在“模组”中开启热重载（BepInEx）。"),
    "zh-TW": dict(bep_title="熱重載", bep_desc="所有模組都需要它，並且無需重啟遊戲即可看到變更。它使用模組載入器 BepInEx，啟動器會自動下載（34 MB）。可隨時移除。",
               bep_status_off="未開啟", bep_status_on="已開啟", bep_status_first="已開啟 · 下次啟動遊戲大約需要一分鐘（僅第一次）",
               bep_enable="開啟", bep_disable="移除 BepInEx", bep_installing="正在下載 BepInEx… {pct}%", bep_installed="已開啟熱重載。",
               bep_removed="已移除 BepInEx：遊戲恢復原樣。", bep_download_failed="無法下載 BepInEx（{err}）。",
               bep_no_plugin="此啟動器未包含模組外掛。", bep_busy="請先關閉遊戲。",
               mods_live_restart="對戰會一直使用開始時的模組。有其他玩家的房間會保持不變，直到你離開。",
               mods_locked_room="模組的變更會在你離開房間後顯示。",
               mods_locked_match="模組的變更會在對戰結束後顯示。",
               mods_off_bep="模組不會在遊戲中顯示：請在「模組」中開啟熱重載（BepInEx）。"),
}
for _l, _d in _BEP.items():
    S[_l].update(_d)

# Automatic BepInEx install when opening the launcher (log)
_BEP_AUTO = {
    "en": dict(bep_installing_log="Installing BepInEx, the mod loader… (34 MB download, first time only)",
               bep_ready_log="BepInEx installed. The game will take about a minute to start next time (first time only).",
               bep_failed_log="{err} You can still play without it; the launcher will try again next time.",
               bep_wait="Waiting for BepInEx to finish installing…",
               bep_setup="Setting up BepInEx…"),
    "es": dict(bep_installing_log="Instalando BepInEx, el cargador de mods… (descarga de 34 MB, solo la primera vez)",
               bep_ready_log="BepInEx instalado. El próximo arranque del juego tarda un minuto (solo la primera vez).",
               bep_failed_log="{err} Puedes jugar igualmente sin él; el lanzador lo volverá a intentar la próxima vez.",
               bep_wait="Esperando a que termine de instalarse BepInEx…",
               bep_setup="Preparando BepInEx…"),
    "fr": dict(bep_installing_log="Installation de BepInEx, le chargeur de mods… (téléchargement de 34 Mo, la première fois seulement)",
               bep_ready_log="BepInEx installé. Le prochain lancement du jeu prend environ une minute (la première fois seulement).",
               bep_failed_log="{err} Vous pouvez quand même jouer sans lui ; le lanceur réessaiera la prochaine fois.",
               bep_wait="En attente de la fin de l'installation de BepInEx…",
               bep_setup="Configuration de BepInEx…"),
    "it": dict(bep_installing_log="Installazione di BepInEx, il caricatore di mod… (download di 34 MB, solo la prima volta)",
               bep_ready_log="BepInEx installato. Il prossimo avvio del gioco richiede circa un minuto (solo la prima volta).",
               bep_failed_log="{err} Puoi giocare comunque senza; il launcher riproverà la prossima volta.",
               bep_wait="In attesa che finisca l'installazione di BepInEx…",
               bep_setup="Preparazione di BepInEx…"),
    "de": dict(bep_installing_log="BepInEx, der Mod-Loader, wird installiert… (34 MB Download, nur beim ersten Mal)",
               bep_ready_log="BepInEx installiert. Der nächste Spielstart dauert etwa eine Minute (nur beim ersten Mal).",
               bep_failed_log="{err} Du kannst trotzdem ohne spielen; der Launcher versucht es beim nächsten Mal erneut.",
               bep_wait="Warte, bis BepInEx fertig installiert ist…",
               bep_setup="BepInEx wird eingerichtet…"),
    "pt": dict(bep_installing_log="Instalando o BepInEx, o carregador de mods… (download de 34 MB, só na primeira vez)",
               bep_ready_log="BepInEx instalado. A próxima abertura do jogo leva cerca de um minuto (só na primeira vez).",
               bep_failed_log="{err} Você pode jogar sem ele mesmo assim; o launcher vai tentar de novo da próxima vez.",
               bep_wait="Aguardando o BepInEx terminar de instalar…",
               bep_setup="Preparando o BepInEx…"),
    "ru": dict(bep_installing_log="Установка BepInEx, загрузчика модов… (загрузка 34 МБ, только в первый раз)",
               bep_ready_log="BepInEx установлен. Следующий запуск игры займёт около минуты (только в первый раз).",
               bep_failed_log="{err} Играть можно и без него; лаунчер попробует снова в следующий раз.",
               bep_wait="Ожидание завершения установки BepInEx…",
               bep_setup="Настройка BepInEx…"),
    "ja": dict(bep_installing_log="MODローダーのBepInExをインストール中…（34 MBのダウンロード、初回のみ）",
               bep_ready_log="BepInExをインストールしました。次のゲーム起動には約1分かかります（初回のみ）。",
               bep_failed_log="{err} BepInExなしでも遊べます。次回またインストールを試します。",
               bep_wait="BepInExのインストール完了を待っています…",
               bep_setup="BepInExを準備中…"),
    "ko": dict(bep_installing_log="모드 로더 BepInEx 설치 중… (34 MB 다운로드, 처음 한 번만)",
               bep_ready_log="BepInEx를 설치했습니다. 다음 게임 시작은 약 1분 걸립니다(처음 한 번만).",
               bep_failed_log="{err} 없어도 플레이할 수 있습니다. 런처가 다음에 다시 시도합니다.",
               bep_wait="BepInEx 설치가 끝나기를 기다리는 중…",
               bep_setup="BepInEx 준비 중…"),
    "zh-CN": dict(bep_installing_log="正在安装模组加载器 BepInEx…（下载 34 MB，仅首次）",
                  bep_ready_log="已安装 BepInEx。下次启动游戏大约需要一分钟（仅首次）。",
                  bep_failed_log="{err} 没有它也可以游玩；启动器下次会再试。",
                  bep_wait="正在等待 BepInEx 安装完成…",
                  bep_setup="正在准备 BepInEx…"),
    "zh-TW": dict(bep_installing_log="正在安裝模組載入器 BepInEx…（下載 34 MB，僅首次）",
                  bep_ready_log="已安裝 BepInEx。下次啟動遊戲大約需要一分鐘（僅首次）。",
                  bep_failed_log="{err} 沒有它也可以遊玩；啟動器下次會再試。",
                  bep_wait="正在等待 BepInEx 安裝完成…",
                  bep_setup="正在準備 BepInEx…"),
}
for _l, _d in _BEP_AUTO.items():
    S[_l].update(_d)

_TXT = {
    "en": ("Messages", "Stamp messages", "The message shown in the match when you send each stamp. Leave it empty for no message.", "Saved."),
    "es": ("Mensajes", "Mensajes de los stickers", "El mensaje que sale en la partida al mandar cada sticker. Déjalo vacío si no quieres mensaje.", "Guardado."),
    "fr": ("Messages", "Messages des stickers", "Le message affiché en partie quand vous envoyez chaque sticker. Laissez vide pour ne pas en avoir.", "Enregistré."),
    "it": ("Messaggi", "Messaggi degli sticker", "Il messaggio che compare in partita quando invii ogni sticker. Lascialo vuoto per non averne.", "Salvato."),
    "de": ("Nachrichten", "Sticker-Nachrichten", "Die Nachricht, die im Spiel erscheint, wenn du den Sticker sendest. Leer lassen für keine Nachricht.", "Gespeichert."),
    "pt": ("Mensagens", "Mensagens dos emojis", "A mensagem que aparece na partida ao enviar cada emoji. Deixe vazio para não ter mensagem.", "Salvo."),
    "ru": ("Сообщения", "Сообщения шаблонов", "Сообщение, которое появляется в партии, когда вы отправляете шаблон. Оставьте пустым, если оно не нужно.", "Сохранено."),
    "ja": ("メッセージ", "スタンプのメッセージ", "スタンプを送ったときに対戦中に表示されるメッセージです。空欄にすると表示されません。", "保存しました。"),
    "ko": ("메시지", "스탬프 메시지", "스탬프를 보낼 때 게임에 표시되는 메시지입니다. 비워 두면 표시되지 않습니다.", "저장했습니다."),
    "zh-CN": ("消息", "表情消息", "发送每个表情时在对战中显示的消息。留空则不显示。", "已保存。"),
    "zh-TW": ("訊息", "貼圖訊息", "傳送每個貼圖時在對戰中顯示的訊息。留空則不顯示。", "已儲存。"),
}
for _l, (_b, _ti, _d, _s) in _TXT.items():
    S[_l].update(mods_texts_btn=_b, mods_texts_title=_ti, mods_texts_desc=_d, mods_text_saved=_s)

# Which game stamp each mod stamp is equivalent to (so the AIs reply to it)
_MEANS = {
    "en": ("The image on the right is the game stamp yours counts as, so the AIs can reply to it. Leave it empty and they won't reply.", "Counts as…", "None"),
    "es": ("La imagen de la derecha es el sticker del juego al que equivale el tuyo, para que las IA puedan contestarle. Si la dejas vacía, no contestan.", "Equivale a…", "Ninguno"),
    "fr": ("L'image de droite est le sticker du jeu auquel le vôtre correspond, pour que les IA puissent y répondre. Si elle est vide, elles ne répondent pas.", "Correspond à…", "Aucun"),
    "it": ("L'immagine a destra è lo sticker del gioco a cui corrisponde il tuo, così le IA possono rispondere. Se la lasci vuota, non rispondono.", "Corrisponde a…", "Nessuno"),
    "de": ("Das Bild rechts ist der Sticker des Spiels, dem deiner entspricht, damit die KIs darauf antworten können. Bleibt es leer, antworten sie nicht.", "Entspricht…", "Keinem"),
    "pt": ("A imagem à direita é o emoji do jogo a que o seu equivale, para que as IAs possam responder. Se ficar vazia, elas não respondem.", "Equivale a…", "Nenhum"),
    "ru": ("Картинка справа — это шаблон игры, которому соответствует ваш, чтобы ИИ могли на него ответить. Если она пустая, ИИ не ответят.", "Соответствует…", "Ничему"),
    "ja": ("右の画像は、そのスタンプがゲームのどのスタンプに当たるかを示します。AIが返事できるようになります。空欄だとAIは返事をしません。", "相当するスタンプ…", "なし"),
    "ko": ("오른쪽 그림은 내 스탬프가 게임의 어떤 스탬프에 해당하는지 나타냅니다. 그래야 AI가 답할 수 있습니다. 비워 두면 답하지 않습니다.", "해당 스탬프…", "없음"),
    "zh-CN": ("右边的图片表示你的表情相当于游戏中的哪个表情，这样 AI 才能回应。留空的话，AI 不会回应。", "相当于…", "无"),
    "zh-TW": ("右邊的圖片表示你的貼圖相當於遊戲中的哪個貼圖，這樣 AI 才能回應。留空的話，AI 不會回應。", "相當於…", "無"),
}
for _l, (_d, _tip, _none) in _MEANS.items():
    S[_l].update(mods_means_desc=_d, mods_means_tip=_tip, mods_means_none=_none)

_MANUAL = {
    "en": "You can download it yourself from {url} and put the file in {folder}, then press “Turn on” again.",
    "es": "Puedes descargarlo tú desde {url} y poner el archivo en {folder}; después pulsa “Activar” otra vez.",
    "fr": "Vous pouvez le télécharger vous-même depuis {url} et placer le fichier dans {folder}, puis appuyer de nouveau sur « Activer ».",
    "it": "Puoi scaricarlo tu da {url} e mettere il file in {folder}; poi premi di nuovo “Attiva”.",
    "de": "Du kannst es selbst von {url} herunterladen und die Datei in {folder} legen; dann erneut auf „Aktivieren“ klicken.",
    "pt": "Você pode baixá-lo de {url} e colocar o arquivo em {folder}; depois clique em “Ativar” de novo.",
    "ru": "Можно скачать его самостоятельно с {url} и положить файл в {folder}, а затем снова нажать «Включить».",
    "ja": "{url} から自分でダウンロードし、ファイルを {folder} に置いてから、もう一度「オンにする」を押してください。",
    "ko": "{url}에서 직접 내려받아 파일을 {folder}에 넣은 뒤 “켜기”를 다시 누르세요.",
    "zh-CN": "你可以自行从 {url} 下载，把文件放到 {folder}，然后再次点击“开启”。",
    "zh-TW": "你可以自行從 {url} 下載，把檔案放到 {folder}，然後再次點選「開啟」。",
}
for _l, _v in _MANUAL.items():
    S[_l]["bep_manual"] = _v

# --- mods of the players who join ---------------------------------------------------------
_OFFER = {
    "en": dict(mods_sending="Sending your mods to the server… ({mb} MB)",
               mods_upload_failed="Couldn't send your stamps and avatars ({err}).",
               mods_shared="✓ Your mods were shared with room {room} ({what}).",
               mods_shared_by="✓ {player}'s mods are in your game ({what}).", mods_live_updated="✓ Mods updated in the game.",
               shared_n_stamps="{n} {n:stamp|stamps}", shared_n_avatars="{n} {n:avatar|avatars}", shared_n_models="{n} {n:model|models}",
               shared_n_anims="{n} {n:animation|animations}", shared_n_chars="{n} {n:new character|new characters}", shared_n_stages="{n} {n:scenario|scenarios}",
               mods_offer_timeout="✗ Your stamps and avatars didn't reach the server (the host may have hot reload off): the other players won't see them.",
               host_left_win="The host left mid-match: it counts as a win for you (+{points} points).",
               mods_offer_need_live="✗ {player}'s mods couldn't be added to your room: turn on hot reload (in the Mods window)."),
    "es": dict(mods_sending="Enviando tus mods al servidor… ({mb} MB)",
               mods_upload_failed="No he podido enviar tus stickers y avatares ({err}).",
               mods_shared="✓ Tus mods se han compartido con la sala {room} ({what}).",
               mods_shared_by="✓ Los mods de {player} están en tu juego ({what}).", mods_live_updated="✓ Mods actualizados en el juego.",
               shared_n_stamps="{n} {n:sticker|stickers}", shared_n_avatars="{n} {n:avatar|avatares}", shared_n_models="{n} {n:modelo|modelos}",
               shared_n_anims="{n} {n:animación|animaciones}", shared_n_chars="{n} {n:personaje nuevo|personajes nuevos}", shared_n_stages="{n} {n:escenario|escenarios}",
               mods_offer_timeout="✗ Tus stickers y avatares no han llegado al servidor (puede que el anfitrión tenga la recarga en caliente desactivada): los demás jugadores no los verán.",
               host_left_win="El anfitrión ha desaparecido a mitad de partida: cuenta como victoria para ti (+{points} puntos).",
               mods_offer_need_live="✗ No se han podido añadir los mods de {player} a tu sala: activa la recarga en caliente (ventana de Mods)."),
    "fr": dict(mods_sending="Envoi de vos mods au serveur… ({mb} Mo)",
               mods_upload_failed="Impossible d'envoyer vos stickers et avatars ({err}).",
               mods_shared="✓ Vos mods ont été partagés avec le salon {room} ({what}).",
               mods_shared_by="✓ Les mods de {player} sont dans votre jeu ({what}).", mods_live_updated="✓ Mods mis à jour dans le jeu.",
               shared_n_stamps="{n} {n:sticker|stickers}", shared_n_avatars="{n} {n:avatar|avatars}", shared_n_models="{n} {n:modèle|modèles}",
               shared_n_anims="{n} {n:animation|animations}", shared_n_chars="{n} {n:nouveau personnage|nouveaux personnages}", shared_n_stages="{n} {n:scénario|scénarios}",
               mods_offer_timeout="✗ Vos stickers et avatars ne sont pas arrivés au serveur (l'hôte a peut-être désactivé le rechargement à chaud) : les autres joueurs ne les verront pas.",
               host_left_win="L'hôte a disparu en pleine partie : cela compte comme une victoire pour vous (+{points} points).",
               mods_offer_need_live="✗ Les mods de {player} n'ont pas pu être ajoutés à votre salon : activez le rechargement à chaud (fenêtre Mods)."),
    "it": dict(mods_sending="Invio dei tuoi mod al server… ({mb} MB)",
               mods_upload_failed="Impossibile inviare i tuoi sticker e avatar ({err}).",
               mods_shared="✓ I tuoi mod sono stati condivisi con la stanza {room} ({what}).",
               mods_shared_by="✓ I mod di {player} sono nel tuo gioco ({what}).", mods_live_updated="✓ Mod aggiornati nel gioco.",
               shared_n_stamps="{n} {n:sticker|sticker}", shared_n_avatars="{n} {n:avatar|avatar}", shared_n_models="{n} {n:modello|modelli}",
               shared_n_anims="{n} {n:animazione|animazioni}", shared_n_chars="{n} {n:nuovo personaggio|nuovi personaggi}", shared_n_stages="{n} {n:scenario|scenari}",
               mods_offer_timeout="✗ I tuoi sticker e avatar non sono arrivati al server (forse l'host ha la ricarica a caldo disattivata): gli altri giocatori non li vedranno.",
               host_left_win="L'host è sparito a metà partita: conta come una vittoria per te (+{points} punti).",
               mods_offer_need_live="✗ Non è stato possibile aggiungere i mod di {player} alla tua stanza: attiva la ricarica a caldo (finestra Mod)."),
    "de": dict(mods_sending="Sende deine Mods an den Server… ({mb} MB)",
               mods_upload_failed="Deine Sticker und Avatare konnten nicht gesendet werden ({err}).",
               mods_shared="✓ Deine Mods wurden mit Raum {room} geteilt ({what}).",
               mods_shared_by="✓ Die Mods von {player} sind in deinem Spiel ({what}).", mods_live_updated="✓ Mods im Spiel aktualisiert.",
               shared_n_stamps="{n} {n:Sticker|Sticker}", shared_n_avatars="{n} {n:Avatar|Avatare}", shared_n_models="{n} {n:Modell|Modelle}",
               shared_n_anims="{n} {n:Animation|Animationen}", shared_n_chars="{n} {n:neue Figur|neue Figuren}", shared_n_stages="{n} {n:Szenario|Szenarien}",
               mods_offer_timeout="✗ Deine Sticker und Avatare sind nicht auf dem Server angekommen (der Host hat Hot Reload vielleicht aus): Die anderen Spieler sehen sie nicht.",
               host_left_win="Der Host ist mitten im Spiel verschwunden: Das zählt als Sieg für dich (+{points} Punkte).",
               mods_offer_need_live="✗ Die Mods von {player} konnten deinem Raum nicht hinzugefügt werden: Aktiviere Hot Reload (Mods-Fenster)."),
    "pt": dict(mods_sending="Enviando seus mods ao servidor… ({mb} MB)",
               mods_upload_failed="Não foi possível enviar seus emojis e avatares ({err}).",
               mods_shared="✓ Seus mods foram compartilhados com a sala {room} ({what}).",
               mods_shared_by="✓ Os mods de {player} estão no seu jogo ({what}).", mods_live_updated="✓ Mods atualizados no jogo.",
               shared_n_stamps="{n} {n:emoji|emojis}", shared_n_avatars="{n} {n:avatar|avatares}", shared_n_models="{n} {n:modelo|modelos}",
               shared_n_anims="{n} {n:animação|animações}", shared_n_chars="{n} {n:novo personagem|novos personagens}", shared_n_stages="{n} {n:cenário|cenários}",
               mods_offer_timeout="✗ Seus emojis e avatares não chegaram ao servidor (talvez o host esteja com a recarga instantânea desligada): os outros jogadores não vão vê-los.",
               host_left_win="O host sumiu no meio da partida: conta como vitória para você (+{points} pontos).",
               mods_offer_need_live="✗ Não foi possível adicionar os mods de {player} à sua sala: ative a recarga instantânea (janela Mods)."),
    "ru": dict(mods_sending="Отправка ваших модов на сервер… ({mb} МБ)",
               mods_upload_failed="Не удалось отправить ваши шаблоны и аватары ({err}).",
               mods_shared="✓ Ваши моды отправлены в комнату {room} ({what}).",
               mods_shared_by="✓ Моды игрока {player} теперь в вашей игре ({what}).", mods_live_updated="✓ Моды в игре обновлены.",
               shared_n_stamps="шаблоны: {n}", shared_n_avatars="аватары: {n}", shared_n_models="модели: {n}",
               shared_n_anims="анимации: {n}", shared_n_chars="новые персонажи: {n}", shared_n_stages="сценарии: {n}",
               mods_offer_timeout="✗ Ваши шаблоны и аватары не попали на сервер (возможно, у организатора выключена горячая перезагрузка): другие игроки их не увидят.",
               host_left_win="Организатор пропал посреди партии: это засчитывается вам как победа (+{points} очков).",
               mods_offer_need_live="✗ Не удалось добавить моды игрока {player} в вашу комнату: включите горячую перезагрузку (окно модов)."),
    "ja": dict(mods_sending="あなたのMODをサーバーに送信中…（{mb} MB）",
               mods_upload_failed="あなたのスタンプとアバターを送信できませんでした（{err}）。",
               mods_shared="✓ あなたのMODをルーム {room} に共有しました（{what}）。",
               mods_shared_by="✓ {player} のMODをゲームに追加しました（{what}）。", mods_live_updated="✓ ゲーム内のMODを更新しました。",
               shared_n_stamps="スタンプ {n}", shared_n_avatars="アバター {n}", shared_n_models="モデル {n}",
               shared_n_anims="アニメーション {n}", shared_n_chars="新キャラクター {n}", shared_n_stages="ステージ {n}",
               mods_offer_timeout="✗ あなたのスタンプとアバターがサーバーに届きませんでした（オーナーのホットリロードがオフかもしれません）。ほかのプレイヤーには表示されません。",
               host_left_win="対戦中にオーナーがいなくなりました。あなたの勝利になります（+{points}ポイント）。",
               mods_offer_need_live="✗ {player} のMODをあなたのルームに追加できませんでした。ホットリロード（MODウィンドウ）をオンにしてください。"),
    "ko": dict(mods_sending="내 모드를 서버에 보내는 중… ({mb} MB)",
               mods_upload_failed="내 스탬프와 아바타를 보내지 못했습니다({err}).",
               mods_shared="✓ 내 모드를 방 {room}에 공유했습니다({what}).",
               mods_shared_by="✓ {player} 님의 모드가 게임에 들어왔습니다({what}).", mods_live_updated="✓ 게임의 모드를 업데이트했습니다.",
               shared_n_stamps="스탬프 {n}개", shared_n_avatars="아바타 {n}개", shared_n_models="모델 {n}개",
               shared_n_anims="애니메이션 {n}개", shared_n_chars="새 캐릭터 {n}명", shared_n_stages="스테이지 {n}개",
               mods_offer_timeout="✗ 내 스탬프와 아바타가 서버에 들어가지 못했습니다(방장의 실시간 반영이 꺼져 있을 수 있습니다): 다른 플레이어에게는 보이지 않습니다.",
               host_left_win="대전 도중 방장이 사라졌습니다: 당신의 승리로 기록됩니다 (+{points}포인트).",
               mods_offer_need_live="✗ {player} 님의 모드를 내 방에 추가하지 못했습니다: 실시간 반영(모드 창)을 켜세요."),
    "zh-CN": dict(mods_sending="正在把你的模组发送到服务器…（{mb} MB）",
               mods_upload_failed="无法发送你的表情和头像（{err}）。",
               mods_shared="✓ 你的模组已分享到房间 {room}（{what}）。",
               mods_shared_by="✓ {player} 的模组已加入你的游戏（{what}）。", mods_live_updated="✓ 游戏中的模组已更新。",
               shared_n_stamps="{n} 个表情", shared_n_avatars="{n} 个头像", shared_n_models="{n} 个模型",
               shared_n_anims="{n} 个动画", shared_n_chars="{n} 个新角色", shared_n_stages="{n} 个场景",
               mods_offer_timeout="✗ 你的表情和头像没有到达服务器（房主可能关闭了热重载）：其他玩家看不到它们。",
               host_left_win="房主在对战中途消失了：算作你获胜（+{points} 积分）。",
               mods_offer_need_live="✗ 无法将 {player} 的模组加入你的房间：请开启热重载（模组窗口）。"),
    "zh-TW": dict(mods_sending="正在把你的模組傳送到伺服器…（{mb} MB）",
               mods_upload_failed="無法傳送你的貼圖和頭像（{err}）。",
               mods_shared="✓ 你的模組已分享到房間 {room}（{what}）。",
               mods_shared_by="✓ {player} 的模組已加入你的遊戲（{what}）。", mods_live_updated="✓ 遊戲中的模組已更新。",
               shared_n_stamps="{n} 個貼圖", shared_n_avatars="{n} 個頭像", shared_n_models="{n} 個模型",
               shared_n_anims="{n} 個動畫", shared_n_chars="{n} 個新角色", shared_n_stages="{n} 個場景",
               mods_offer_timeout="✗ 你的貼圖和頭像沒有到達伺服器（房主可能關閉了熱重載）：其他玩家看不到它們。",
               host_left_win="房主在對戰中途消失了：算作你獲勝（+{points} 點）。",
               mods_offer_need_live="✗ 無法將 {player} 的模組加入你的房間：請開啟熱重載（模組視窗）。"),
}
for _l, _d in _OFFER.items():
    S[_l].update(_d)

# --- Discord Rich Presence while the game is open from the launcher (discordrpc.py; never the roles) -------------
_PRESENCE = {
    "en": dict(presence_solo="Playing solo", presence_host="Hosting a game", presence_join="Playing online",
               presence_menu="In the menus", presence_room="In a room", presence_match="In a match",
               presence_turn="In a match · Turn {turn} of {max}", presence_async="In an async match",
               presence_title="Discord Rich Presence", presence_show="On", presence_hide="Off",
               presence_desc="Your Discord friends see if you're in a room or a match, and which turn it is. They never see your role. Works when you open the game from the launcher and Discord is open on this PC."),
    "es": dict(presence_solo="Jugando solo", presence_host="Anfitrión de una partida", presence_join="Jugando en línea",
               presence_menu="En los menús", presence_room="En una sala", presence_match="En una partida",
               presence_turn="En una partida · Turno {turn} de {max}", presence_async="En una partida asíncrona",
               presence_title="Discord Rich Presence", presence_show="Activado", presence_hide="Desactivado",
               presence_desc="Tus amigos de Discord ven si estás en una sala o en una partida, y en qué turno. Nunca ven tu rol. Funciona si abres el juego desde el lanzador y Discord está abierto en este PC."),
    "fr": dict(presence_solo="Joue en solo", presence_host="Héberge une partie", presence_join="Joue en ligne",
               presence_menu="Dans les menus", presence_room="Dans un salon", presence_match="En partie",
               presence_turn="En partie · Tour {turn} sur {max}", presence_async="En partie asynchrone",
               presence_title="Discord Rich Presence", presence_show="Activé", presence_hide="Désactivé",
               presence_desc="Vos amis Discord voient si vous êtes dans un salon ou en partie, et à quel tour. Ils ne voient jamais votre rôle. Fonctionne si vous ouvrez le jeu depuis le lanceur et que Discord est ouvert sur ce PC."),
    "it": dict(presence_solo="Gioca da solo", presence_host="Ospita una partita", presence_join="Gioca online",
               presence_menu="Nei menu", presence_room="In una stanza", presence_match="In partita",
               presence_turn="In partita · Turno {turn} di {max}", presence_async="In una partita asincrona",
               presence_title="Discord Rich Presence", presence_show="Attivo", presence_hide="Disattivato",
               presence_desc="I tuoi amici su Discord vedono se sei in una stanza o in partita, e a che turno. Non vedono mai il tuo ruolo. Funziona se apri il gioco dal launcher e Discord è aperto su questo PC."),
    "de": dict(presence_solo="Spielt allein", presence_host="Hostet ein Spiel", presence_join="Spielt online",
               presence_menu="In den Menüs", presence_room="In einem Raum", presence_match="In einem Spiel",
               presence_turn="In einem Spiel · Runde {turn} von {max}", presence_async="In einem asynchronen Spiel",
               presence_title="Discord Rich Presence", presence_show="An", presence_hide="Aus",
               presence_desc="Deine Discord-Freunde sehen, ob du in einem Raum oder in einem Spiel bist und welche Runde läuft. Deine Rolle sehen sie nie. Funktioniert, wenn du das Spiel über den Launcher öffnest und Discord auf diesem PC offen ist."),
    "pt": dict(presence_solo="Jogando sozinho", presence_host="Hospedando uma partida", presence_join="Jogando online",
               presence_menu="Nos menus", presence_room="Em uma sala", presence_match="Em uma partida",
               presence_turn="Em uma partida · Turno {turn} de {max}", presence_async="Em uma partida assíncrona",
               presence_title="Discord Rich Presence", presence_show="Ativado", presence_hide="Desativado",
               presence_desc="Seus amigos do Discord veem se você está em uma sala ou em uma partida, e em qual turno. Eles nunca veem o seu papel. Funciona se você abrir o jogo pelo launcher e o Discord estiver aberto neste PC."),
    "ru": dict(presence_solo="Играет один", presence_host="Организует игру", presence_join="Играет онлайн",
               presence_menu="В меню", presence_room="В комнате", presence_match="В партии",
               presence_turn="В партии · Ход {turn} из {max}", presence_async="В асинхронной партии",
               presence_title="Discord Rich Presence", presence_show="Включено", presence_hide="Выключено",
               presence_desc="Друзья в Discord видят, в комнате вы или в партии и какой идёт ход. Вашу роль они никогда не видят. Работает, если игра открыта из лаунчера, а Discord открыт на этом ПК."),
    "ja": dict(presence_solo="ひとりで遊んでいます", presence_host="ルームのオーナー", presence_join="オンラインで遊んでいます",
               presence_menu="メニュー画面", presence_room="ルームで待機中", presence_match="対戦中",
               presence_turn="対戦中 · ターン {turn}/{max}", presence_async="非同期対戦中",
               presence_title="Discord Rich Presence", presence_show="オン", presence_hide="オフ",
               presence_desc="Discordのフレンドに、ルームにいるか対戦中か、何ターン目かが表示されます。役職は表示されません。ランチャーからゲームを開き、このPCでDiscordを開いているときに使えます。"),
    "ko": dict(presence_solo="혼자 플레이 중", presence_host="방장으로 플레이 중", presence_join="온라인 플레이 중",
               presence_menu="메뉴에 있음", presence_room="방에 있음", presence_match="대전 중",
               presence_turn="대전 중 · {max}턴 중 {turn}턴", presence_async="비동기 대전 중",
               presence_title="Discord Rich Presence", presence_show="켜짐", presence_hide="꺼짐",
               presence_desc="Discord 친구들에게 내가 방에 있는지 대전 중인지, 몇 번째 턴인지 보입니다. 역할은 절대 보이지 않습니다. 런처에서 게임을 열고 이 PC에 Discord가 열려 있으면 작동합니다."),
    "zh-CN": dict(presence_solo="单人游玩中", presence_host="正在当主机", presence_join="在线游玩中",
               presence_menu="在菜单中", presence_room="在房间中", presence_match="对局中",
               presence_turn="对局中 · 第 {turn}/{max} 回合", presence_async="异步对局中",
               presence_title="Discord Rich Presence", presence_show="开", presence_hide="关",
               presence_desc="你的 Discord 好友能看到你在房间里还是在对战中，以及第几回合。他们绝不会看到你的身份。从启动器打开游戏，并在这台电脑上打开 Discord 时有效。"),
    "zh-TW": dict(presence_solo="單人遊玩中", presence_host="正在擔任主機", presence_join="線上遊玩中",
               presence_menu="在選單中", presence_room="在房間中", presence_match="對局中",
               presence_turn="對局中 · 第 {turn}/{max} 回合", presence_async="非同步對局中",
               presence_title="Discord Rich Presence", presence_show="開", presence_hide="關",
               presence_desc="你的 Discord 好友能看到你在房間裡還是在對戰中，以及第幾回合。他們絕不會看到你的身分。從啟動器開啟遊戲，並在這台電腦上開啟 Discord 時有效。"),
}
for _l, _d in _PRESENCE.items():
    S[_l].update(_d)
S['en'].update(invite_unreachable="Discord invite from {name}: their server can't be reached from here. If you play over Radmin VPN, check you're both in the same network.", invite_joining='Discord invite from {name}: joining their server…', invite_room='Discord invite from {name}: the game will offer you their room.', invite_busy='Discord invite from {name}: end your session or close the game first, then accept it again.')
S['es'].update(invite_unreachable='Invitación de Discord de {name}: no se llega a su servidor desde aquí. Si jugáis por Radmin VPN, comprobad que estáis en la misma red.', invite_joining='Invitación de Discord de {name}: entrando en su servidor…', invite_room='Invitación de Discord de {name}: el juego te ofrecerá su sala.', invite_busy='Invitación de Discord de {name}: termina tu sesión o cierra el juego primero y vuelve a aceptarla.')
S['fr'].update(invite_unreachable="Invitation Discord de {name} : son serveur est injoignable d'ici. Si vous jouez via Radmin VPN, vérifiez que vous êtes dans le même réseau.", invite_joining='Invitation Discord de {name} : connexion à son serveur…', invite_room='Invitation Discord de {name} : le jeu va vous proposer son salon.', invite_busy="Invitation Discord de {name} : terminez d'abord votre session ou fermez le jeu, puis acceptez-la à nouveau.")
S['it'].update(invite_unreachable='Invito Discord da {name}: il suo server non è raggiungibile da qui. Se giocate con Radmin VPN, controllate di essere nella stessa rete.', invite_joining='Invito Discord da {name}: entro nel suo server…', invite_room='Invito Discord da {name}: il gioco ti proporrà la sua stanza.', invite_busy='Invito Discord da {name}: prima termina la sessione o chiudi il gioco, poi accettalo di nuovo.')
S['de'].update(invite_unreachable='Discord-Einladung von {name}: Sein Server ist von hier nicht erreichbar. Wenn ihr über Radmin VPN spielt, prüft, ob ihr im selben Netzwerk seid.', invite_joining='Discord-Einladung von {name}: Verbinde mit dem Server…', invite_room='Discord-Einladung von {name}: Das Spiel bietet dir den Raum an.', invite_busy='Discord-Einladung von {name}: Beende zuerst deine Sitzung oder schließe das Spiel und nimm sie dann erneut an.')
S['pt'].update(invite_unreachable='Convite do Discord de {name}: não dá para alcançar o servidor daqui. Se vocês jogam pelo Radmin VPN, confiram se estão na mesma rede.', invite_joining='Convite do Discord de {name}: entrando no servidor…', invite_room='Convite do Discord de {name}: o jogo vai te oferecer a sala.', invite_busy='Convite do Discord de {name}: encerre sua sessão ou feche o jogo primeiro e aceite de novo.')
S['ru'].update(invite_unreachable='Приглашение в Discord от {name}: его сервер отсюда недоступен. Если вы играете через Radmin VPN, проверьте, что вы в одной сети.', invite_joining='Приглашение в Discord от {name}: подключаемся к серверу…', invite_room='Приглашение в Discord от {name}: игра предложит вам комнату.', invite_busy='Приглашение в Discord от {name}: сначала завершите сеанс или закройте игру, затем примите его снова.')
S['ja'].update(invite_unreachable='{name} からのDiscord招待：ここから相手のサーバーに接続できません。Radmin VPNで遊ぶ場合は、同じネットワークに入っているか確認してください。', invite_joining='{name} からのDiscord招待：サーバーに接続しています…', invite_room='{name} からのDiscord招待：ゲームでルームへの参加を確認します。', invite_busy='{name} からのDiscord招待：先にセッションを終了するかゲームを閉じてから、もう一度承諾してください。')
S['ko'].update(invite_unreachable='{name} 님의 Discord 초대: 여기에서 상대 서버에 접속할 수 없습니다. Radmin VPN으로 플레이한다면 같은 네트워크에 있는지 확인하세요.', invite_joining='{name} 님의 Discord 초대: 서버에 접속하는 중…', invite_room='{name} 님의 Discord 초대: 게임에서 방 참가를 묻습니다.', invite_busy='{name} 님의 Discord 초대: 먼저 세션을 끝내거나 게임을 닫은 뒤 다시 수락하세요.')
S['zh-CN'].update(invite_unreachable='来自 {name} 的 Discord 邀请：从这里无法连接其服务器。如果你们通过 Radmin VPN 游玩，请确认你们在同一网络中。', invite_joining='来自 {name} 的 Discord 邀请：正在连接其服务器…', invite_room='来自 {name} 的 Discord 邀请：游戏会询问你是否进入其房间。', invite_busy='来自 {name} 的 Discord 邀请：请先结束当前会话或关闭游戏，然后再次接受。')
S['zh-TW'].update(invite_unreachable='來自 {name} 的 Discord 邀請：從這裡無法連線至其伺服器。如果你們透過 Radmin VPN 遊玩，請確認你們在同一網路中。', invite_joining='來自 {name} 的 Discord 邀請：正在連線至其伺服器…', invite_room='來自 {name} 的 Discord 邀請：遊戲會詢問你是否進入其房間。', invite_busy='來自 {name} 的 Discord 邀請：請先結束目前的工作階段或關閉遊戲，然後再次接受。')

# mods window with tabs
_MODTABS = {
    "en": dict(mods_tab_general="Settings", mods_tab_stamps="Stamps", mods_tab_avatars="Avatars",
               mods_none_stamps="You don't have any stamps yet.", mods_none_avatars="You don't have any avatars yet.",
               mods_n_stamps="{n} {n:stamp|stamps}", mods_n_avatars="{n} {n:avatar|avatars}", mods_tab_images="Stamps & avatars"),
    "es": dict(mods_tab_general="Ajustes", mods_tab_stamps="Stickers", mods_tab_avatars="Avatares",
               mods_none_stamps="Todavía no tienes stickers.", mods_none_avatars="Todavía no tienes avatares.",
               mods_n_stamps="{n} {n:sticker|stickers}", mods_n_avatars="{n} {n:avatar|avatares}", mods_tab_images="Stickers y avatares"),
    "fr": dict(mods_tab_general="Paramètres", mods_tab_stamps="Stickers", mods_tab_avatars="Avatars",
               mods_none_stamps="Vous n'avez encore aucun sticker.", mods_none_avatars="Vous n'avez encore aucun avatar.",
               mods_n_stamps="{n} {n:sticker|stickers}", mods_n_avatars="{n} {n:avatar|avatars}", mods_tab_images="Stickers et avatars"),
    "it": dict(mods_tab_general="Impostazioni", mods_tab_stamps="Sticker", mods_tab_avatars="Avatar",
               mods_none_stamps="Non hai ancora nessuno sticker.", mods_none_avatars="Non hai ancora nessun avatar.",
               mods_n_stamps="{n} sticker", mods_n_avatars="{n} avatar", mods_tab_images="Sticker e avatar"),
    "de": dict(mods_tab_general="Einstellungen", mods_tab_stamps="Sticker", mods_tab_avatars="Avatare",
               mods_none_stamps="Du hast noch keine Sticker.", mods_none_avatars="Du hast noch keine Avatare.",
               mods_n_stamps="{n} Sticker", mods_n_avatars="{n} {n:Avatar|Avatare}", mods_tab_images="Sticker & Avatare"),
    "pt": dict(mods_tab_general="Configurações", mods_tab_stamps="Emojis", mods_tab_avatars="Avatares",
               mods_none_stamps="Você ainda não tem emojis.", mods_none_avatars="Você ainda não tem avatares.",
               mods_n_stamps="{n} {n:emoji|emojis}", mods_n_avatars="{n} {n:avatar|avatares}", mods_tab_images="Emojis e avatares"),
    "ru": dict(mods_tab_general="Настройки", mods_tab_stamps="Шаблоны", mods_tab_avatars="Аватары",
               mods_none_stamps="У вас пока нет шаблонов.", mods_none_avatars="У вас пока нет аватаров.",
               mods_n_stamps="Шаблоны: {n}", mods_n_avatars="Аватары: {n}", mods_tab_images="Шаблоны и аватары"),
    "ja": dict(mods_tab_general="設定", mods_tab_stamps="スタンプ", mods_tab_avatars="アバター",
               mods_none_stamps="スタンプはまだありません。", mods_none_avatars="アバターはまだありません。",
               mods_n_stamps="スタンプ {n}", mods_n_avatars="アバター {n}", mods_tab_images="スタンプとアバター"),
    "ko": dict(mods_tab_general="설정", mods_tab_stamps="스탬프", mods_tab_avatars="아바타",
               mods_none_stamps="아직 스탬프가 없습니다.", mods_none_avatars="아직 아바타가 없습니다.",
               mods_n_stamps="스탬프 {n}", mods_n_avatars="아바타 {n}", mods_tab_images="스탬프와 아바타"),
    "zh-CN": dict(mods_tab_general="设置", mods_tab_stamps="表情", mods_tab_avatars="头像",
               mods_none_stamps="你还没有表情。", mods_none_avatars="你还没有头像。",
               mods_n_stamps="表情 {n}", mods_n_avatars="头像 {n}", mods_tab_images="表情与头像"),
    "zh-TW": dict(mods_tab_general="設定", mods_tab_stamps="貼圖", mods_tab_avatars="頭像",
               mods_none_stamps="你還沒有貼圖。", mods_none_avatars="你還沒有頭像。",
               mods_n_stamps="貼圖 {n}", mods_n_avatars="頭像 {n}", mods_tab_images="貼圖與頭像"),
}
for _l, _d in _MODTABS.items():
    S[_l].update(_d)

# 3D models (swap one character for another)
_MODELS = {
    "en": dict(mods_tab_models="Models", models_original="Original",
               mods_need_bep="Needs hot reload (BepInEx). Turn it on in the Settings tab.",
               models_survivor="Survivor", models_traitor="Traitor"),
    "es": dict(mods_tab_models="Modelos", models_original="Original",
               mods_need_bep="Necesita la recarga en caliente (BepInEx). Actívala en la pestaña Ajustes.",
               models_survivor="Superviviente", models_traitor="Traidor"),
    "fr": dict(mods_tab_models="Modèles", models_original="Original",
               mods_need_bep="Nécessite le rechargement à chaud (BepInEx). Activez-le dans l'onglet Paramètres.",
               models_survivor="Survivante", models_traitor="Traître"),
    "it": dict(mods_tab_models="Modelli", models_original="Originale",
               mods_need_bep="Serve la ricarica a caldo (BepInEx). Attivala nella scheda Impostazioni.",
               models_survivor="Sopravvissuta", models_traitor="Traditore"),
    "de": dict(mods_tab_models="Modelle", models_original="Original",
               mods_need_bep="Braucht Hot Reload (BepInEx). Schalte es im Tab Einstellungen ein.",
               models_survivor="Überlebende", models_traitor="Verräter"),
    "pt": dict(mods_tab_models="Modelos", models_original="Original",
               mods_need_bep="Precisa da recarga instantânea (BepInEx). Ative-a na aba Configurações.",
               models_survivor="Sobrevivente", models_traitor="Traidor"),
    "ru": dict(mods_tab_models="Модели", models_original="Оригинал",
               mods_need_bep="Нужна горячая перезагрузка (BepInEx). Включите её на вкладке «Настройки».",
               models_survivor="Выжившая", models_traitor="Предатель"),
    "ja": dict(mods_tab_models="モデル", models_original="オリジナル",
               mods_need_bep="ホットリロード（BepInEx）が必要です。「設定」タブでオンにしてください。",
               models_survivor="遭難者", models_traitor="トレイター"),
    "ko": dict(mods_tab_models="모델", models_original="원래 모델",
               mods_need_bep="실시간 반영(BepInEx) 기능이 필요합니다. “설정” 탭에서 켜세요.",
               models_survivor="조난자", models_traitor="배신자"),
    "zh-CN": dict(mods_tab_models="模型", models_original="原样",
               mods_need_bep="需要热重载（BepInEx）。请在“设置”页中开启。",
               models_survivor="外来受困者", models_traitor="背叛者"),
    "zh-TW": dict(mods_tab_models="模型", models_original="原樣",
               mods_need_bep="需要熱重載（BepInEx）。請在「設定」頁中開啟。",
               models_survivor="遇難者", models_traitor="背叛者"),
}
for _l, _d in _MODELS.items():
    S[_l].update(_d)

# Custom 3D models (.glb): folder, skeletons and instructions (README.txt in the models folder)
_MODELS_CUSTOM = {
    "en": dict(models_custom_desc="Put a .glb file in the models folder and it appears in the lists above with its file name. To make one, open a character's skeleton (\"skeletons\" folder) in Blender, fit your model to it and export it as glTF Binary (.glb). The README in the folder explains the steps.",
               models_open="Open models folder", models_custom_tag="{name} (yours)",
               models_skel_ok="For a perfect fit, build your model on one of the {n} skeletons in the “skeletons” folder.",
               models_skel_wait="For a perfect fit, build your model on one of the game's skeletons. You get them after opening the game once with hot reload (BepInEx)."),
    "es": dict(models_custom_desc="Pon un archivo .glb en la carpeta de modelos y aparece en las listas de arriba con su nombre de archivo. Para hacer uno, abre en Blender el esqueleto de un personaje (carpeta \"skeletons\"), ajusta tu modelo a él y expórtalo como glTF Binary (.glb). El README de la carpeta explica los pasos.",
               models_open="Abrir carpeta de modelos", models_custom_tag="{name} (tuyo)",
               models_skel_ok="Para que encaje perfecto, haz tu modelo sobre uno de los {n} esqueletos de la carpeta “skeletons”.",
               models_skel_wait="Para que encaje perfecto, haz tu modelo sobre uno de los esqueletos del juego. Los tendrás después de abrir el juego una vez con la recarga en caliente (BepInEx)."),
    "fr": dict(models_custom_desc="Placez un fichier .glb dans le dossier des modèles et il apparaît dans les listes ci-dessus avec son nom de fichier. Pour en créer un, ouvrez le squelette d'un personnage (dossier « skeletons ») dans Blender, ajustez-y votre modèle et exportez-le en glTF Binary (.glb). Le README du dossier explique les étapes.",
               models_open="Ouvrir le dossier des modèles", models_custom_tag="{name} (le vôtre)",
               models_skel_ok="Pour un ajustement parfait, créez votre modèle sur l'un des {n} squelettes du dossier « skeletons ».",
               models_skel_wait="Pour un ajustement parfait, créez votre modèle sur l'un des squelettes du jeu. Vous les aurez après avoir ouvert le jeu une fois avec le rechargement à chaud (BepInEx)."),
    "it": dict(models_custom_desc="Metti un file .glb nella cartella dei modelli e comparirà negli elenchi qui sopra con il nome del file. Per crearne uno, apri in Blender lo scheletro di un personaggio (cartella \"skeletons\"), adattaci il tuo modello ed esportalo come glTF Binary (.glb). Il README della cartella spiega i passaggi.",
               models_open="Apri cartella dei modelli", models_custom_tag="{name} (tuo)",
               models_skel_ok="Per un adattamento perfetto, crea il modello su uno dei {n} scheletri della cartella “skeletons”.",
               models_skel_wait="Per un adattamento perfetto, crea il modello su uno degli scheletri del gioco. Li avrai dopo aver aperto il gioco una volta con la ricarica a caldo (BepInEx)."),
    "de": dict(models_custom_desc="Lege eine .glb-Datei in den Modellordner, dann erscheint sie mit ihrem Dateinamen in den Listen oben. Um eins zu machen, öffne das Skelett einer Figur (Ordner „skeletons“) in Blender, passe dein Modell daran an und exportiere es als glTF Binary (.glb). Die README im Ordner erklärt die Schritte.",
               models_open="Modellordner öffnen", models_custom_tag="{name} (deins)",
               models_skel_ok="Damit es perfekt passt, baue dein Modell auf einem der {n} Skelette im Ordner „skeletons“.",
               models_skel_wait="Damit es perfekt passt, baue dein Modell auf einem der Skelette des Spiels. Du bekommst sie, wenn du das Spiel einmal mit Hot Reload (BepInEx) öffnest."),
    "pt": dict(models_custom_desc="Coloque um arquivo .glb na pasta de modelos e ele aparece nas listas acima com o nome do arquivo. Para fazer um, abra no Blender o esqueleto de um personagem (pasta \"skeletons\"), ajuste seu modelo a ele e exporte como glTF Binary (.glb). O README da pasta explica os passos.",
               models_open="Abrir pasta de modelos", models_custom_tag="{name} (seu)",
               models_skel_ok="Para um encaixe perfeito, faça seu modelo sobre um dos {n} esqueletos da pasta “skeletons”.",
               models_skel_wait="Para um encaixe perfeito, faça seu modelo sobre um dos esqueletos do jogo. Você os terá depois de abrir o jogo uma vez com a recarga instantânea (BepInEx)."),
    "ru": dict(models_custom_desc="Положите файл .glb в папку моделей, и он появится в списках выше под своим именем. Чтобы сделать модель, откройте в Blender скелет персонажа (папка «skeletons»), подгоните под него свою модель и экспортируйте как glTF Binary (.glb). Шаги описаны в README в папке.",
               models_open="Открыть папку моделей", models_custom_tag="{name} (ваша)",
               models_skel_ok="Чтобы модель села идеально, делайте её на одном из скелетов в папке «skeletons» (всего {n}).",
               models_skel_wait="Чтобы модель села идеально, делайте её на одном из скелетов игры. Они появятся, когда вы один раз откроете игру с горячей перезагрузкой (BepInEx)."),
    "ja": dict(models_custom_desc="モデルフォルダーに .glb ファイルを置くと、ファイル名で上のリストに表示されます。作るには、Blenderでキャラクターの骨格（「skeletons」フォルダー）を開き、モデルを合わせて glTF Binary (.glb) で書き出します。手順はフォルダー内の README にあります。",
               models_open="モデルフォルダーを開く", models_custom_tag="{name}（自作）",
               models_skel_ok="ぴったり合わせるには、「skeletons」フォルダーにある {n} 個の骨格のどれかを使ってモデルを作ってください。",
               models_skel_wait="ぴったり合わせるには、ゲームの骨格を使ってモデルを作ってください。骨格は、ホットリロード（BepInEx）でゲームを一度開くと手に入ります。"),
    "ko": dict(models_custom_desc="모델 폴더에 .glb 파일을 넣으면 위 목록에 파일 이름으로 나타납니다. 만들려면 Blender에서 캐릭터의 뼈대(\"skeletons\" 폴더)를 열고 모델을 맞춘 뒤 glTF Binary(.glb)로 내보내세요. 단계는 폴더의 README에 있습니다.",
               models_open="모델 폴더 열기", models_custom_tag="{name} (내 모델)",
               models_skel_ok="완벽하게 맞추려면 “skeletons” 폴더에 있는 뼈대 {n}개 중 하나로 모델을 만드세요.",
               models_skel_wait="완벽하게 맞추려면 게임의 뼈대로 모델을 만드세요. 뼈대는 실시간 반영(BepInEx)을 켜고 게임을 한 번 열면 생깁니다."),
    "zh-CN": dict(models_custom_desc="把 .glb 文件放进模型文件夹，它就会以文件名出现在上面的列表里。制作方法：在 Blender 中打开角色的骨架（“skeletons”文件夹），把你的模型对齐到骨架上，再导出为 glTF Binary (.glb)。文件夹里的 README 有详细步骤。",
               models_open="打开模型文件夹", models_custom_tag="{name}（自制）",
               models_skel_ok="想要完美贴合，请用“skeletons”文件夹中 {n} 个骨架之一来制作模型。",
               models_skel_wait="想要完美贴合，请用游戏的骨架来制作模型。开启热重载（BepInEx）并打开一次游戏后就会得到骨架。"),
    "zh-TW": dict(models_custom_desc="把 .glb 檔案放進模型資料夾，它就會以檔名出現在上面的清單裡。製作方法：在 Blender 中開啟角色的骨架（「skeletons」資料夾），把你的模型對齊到骨架上，再匯出為 glTF Binary (.glb)。資料夾裡的 README 有詳細步驟。",
               models_open="開啟模型資料夾", models_custom_tag="{name}（自製）",
               models_skel_ok="想要完美貼合，請用「skeletons」資料夾中 {n} 個骨架之一來製作模型。",
               models_skel_wait="想要完美貼合，請用遊戲的骨架來製作模型。開啟熱重載（BepInEx）並開啟一次遊戲後就會得到骨架。"),
}
for _l, _d in _MODELS_CUSTOM.items():
    S[_l].update(_d)

# Models in .fbx (converted automatically) and models with another skeleton (adapted automatically)
_MODELS_FBX = {
    "en": dict(models_custom_desc="Put a .fbx or .glb file in the models folder and it appears in the lists above. If it has separate textures, put them all together in a subfolder. Human-shaped models (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) are fitted automatically. The README in the folder explains more.",
               models_convert_error="Couldn't read this model: {err}"),
    "es": dict(models_custom_desc="Pon un archivo .fbx o .glb en la carpeta de modelos y aparece en las listas de arriba. Si tiene texturas aparte, ponlo todo junto en una subcarpeta. Los modelos con forma humana (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) se adaptan solos. El README de la carpeta explica más.",
               models_convert_error="No he podido leer este modelo: {err}"),
    "fr": dict(models_custom_desc="Placez un fichier .fbx ou .glb dans le dossier des modèles et il apparaît dans les listes ci-dessus. S'il a des textures à part, mettez le tout dans un sous-dossier. Les modèles de forme humaine (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) sont adaptés automatiquement. Le README du dossier en dit plus.",
               models_convert_error="Impossible de lire ce modèle : {err}"),
    "it": dict(models_custom_desc="Metti un file .fbx o .glb nella cartella dei modelli e comparirà negli elenchi qui sopra. Se ha texture separate, metti tutto insieme in una sottocartella. I modelli di forma umana (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) vengono adattati da soli. Il README della cartella spiega di più.",
               models_convert_error="Non riesco a leggere questo modello: {err}"),
    "de": dict(models_custom_desc="Lege eine .fbx- oder .glb-Datei in den Modellordner, dann erscheint sie in den Listen oben. Hat sie eigene Texturdateien, lege alles zusammen in einen Unterordner. Menschenförmige Modelle (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) werden automatisch angepasst. Mehr steht in der README im Ordner.",
               models_convert_error="Dieses Modell konnte nicht gelesen werden: {err}"),
    "pt": dict(models_custom_desc="Coloque um arquivo .fbx ou .glb na pasta de modelos e ele aparece nas listas acima. Se tiver texturas separadas, coloque tudo junto em uma subpasta. Modelos com forma humana (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) são ajustados sozinhos. O README da pasta explica mais.",
               models_convert_error="Não consegui ler este modelo: {err}"),
    "ru": dict(models_custom_desc="Положите файл .fbx или .glb в папку моделей, и он появится в списках выше. Если текстуры отдельно, положите всё вместе в подпапку. Модели в форме человека (Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD) подгоняются сами. Подробнее — в README в папке.",
               models_convert_error="Не удалось прочитать эту модель: {err}"),
    "ja": dict(models_custom_desc="モデルフォルダーに .fbx か .glb ファイルを置くと、上のリストに表示されます。テクスチャが別にある場合は、まとめてサブフォルダーに入れてください。人型のモデル（Mixamo、VRChat、VRoid、Blender、3ds Max、MMD）は自動で調整されます。詳しくはフォルダー内の README を見てください。",
               models_convert_error="このモデルを読み込めませんでした: {err}"),
    "ko": dict(models_custom_desc="모델 폴더에 .fbx 또는 .glb 파일을 넣으면 위 목록에 나타납니다. 텍스처가 따로 있으면 하위 폴더에 모두 함께 넣으세요. 사람 형태의 모델(Mixamo, VRChat, VRoid, Blender, 3ds Max, MMD)은 자동으로 맞춰집니다. 자세한 내용은 폴더의 README에 있습니다.",
               models_convert_error="이 모델을 읽을 수 없습니다: {err}"),
    "zh-CN": dict(models_custom_desc="把 .fbx 或 .glb 文件放进模型文件夹，它就会出现在上面的列表里。如果贴图是单独的文件，请把它们一起放进一个子文件夹。人形模型（Mixamo、VRChat、VRoid、Blender、3ds Max、MMD）会自动适配。更多说明见文件夹里的 README。",
               models_convert_error="无法读取这个模型：{err}"),
    "zh-TW": dict(models_custom_desc="把 .fbx 或 .glb 檔案放進模型資料夾，它就會出現在上面的清單裡。如果材質是單獨的檔案，請把它們一起放進一個子資料夾。人形模型（Mixamo、VRChat、VRoid、Blender、3ds Max、MMD）會自動配合。更多說明見資料夾裡的 README。",
               models_convert_error="無法讀取這個模型：{err}"),
}
for _l, _d in _MODELS_FBX.items():
    S[_l].update(_d)

# notices of the .fbx to .glb conversion (fbx2glb.py)
_MODELS_FBX_NOTES = {
    'en': dict(models_tex_missing='Texture not found: {name} (put it next to the model)', models_tex_bad="Couldn't read the texture {name}: save it as PNG", models_mesh_static="The part {name} has no bones, so it won't move",
               models_fbx_old="it's a very old FBX: export it again as FBX 2014 or later", models_fbx_empty="there's no 3D model inside"),
    'es': dict(models_tex_missing='No encuentro la textura {name} (ponla junto al modelo)', models_tex_bad='No puedo leer la textura {name}: guárdala como PNG', models_mesh_static='La pieza {name} no tiene huesos, así que no se moverá',
               models_fbx_old='es un FBX muy antiguo: vuelve a exportarlo como FBX 2014 o posterior', models_fbx_empty='no hay ningún modelo 3D dentro'),
    'fr': dict(models_tex_missing='Texture introuvable : {name} (placez-la à côté du modèle)', models_tex_bad='Impossible de lire la texture {name} : enregistrez-la en PNG', models_mesh_static="La pièce {name} n'a pas d'os, elle ne bougera pas",
               models_fbx_old="c'est un FBX très ancien : réexportez-le en FBX 2014 ou plus récent", models_fbx_empty="il n'y a aucun modèle 3D dedans"),
    'it': dict(models_tex_missing='Texture non trovata: {name} (mettila accanto al modello)', models_tex_bad='Non riesco a leggere la texture {name}: salvala come PNG', models_mesh_static='Il pezzo {name} non ha ossa, quindi non si muoverà',
               models_fbx_old='è un FBX molto vecchio: esportalo di nuovo come FBX 2014 o successivo', models_fbx_empty='non contiene nessun modello 3D'),
    'de': dict(models_tex_missing='Textur nicht gefunden: {name} (lege sie neben das Modell)', models_tex_bad='Die Textur {name} kann nicht gelesen werden: speichere sie als PNG', models_mesh_static='Das Teil {name} hat keine Knochen und bewegt sich daher nicht',
               models_fbx_old='das ist ein sehr altes FBX: exportiere es erneut als FBX 2014 oder neuer', models_fbx_empty='es enthält kein 3D-Modell'),
    'pt': dict(models_tex_missing='Textura não encontrada: {name} (coloque-a junto ao modelo)', models_tex_bad='Não consigo ler a textura {name}: salve-a como PNG', models_mesh_static='A peça {name} não tem ossos, então não vai se mexer',
               models_fbx_old='é um FBX muito antigo: exporte de novo como FBX 2014 ou posterior', models_fbx_empty='não há nenhum modelo 3D dentro'),
    'ru': dict(models_tex_missing='Текстура не найдена: {name} (положите её рядом с моделью)', models_tex_bad='Не удалось прочитать текстуру {name}: сохраните её в PNG', models_mesh_static='У части {name} нет костей, она не будет двигаться',
               models_fbx_old='это очень старый FBX: экспортируйте его заново как FBX 2014 или новее', models_fbx_empty='внутри нет 3D-модели'),
    'ja': dict(models_tex_missing='テクスチャ {name} が見つかりません（モデルと同じ場所に置いてください）', models_tex_bad='テクスチャ {name} を読み込めません：PNG で保存してください', models_mesh_static='パーツ {name} にはボーンがないので動きません',
               models_fbx_old='とても古い FBX です：FBX 2014 以降で書き出し直してください', models_fbx_empty='3Dモデルが入っていません'),
    'ko': dict(models_tex_missing='텍스처를 찾을 수 없습니다: {name} (모델 옆에 두세요)', models_tex_bad='텍스처 {name}을(를) 읽을 수 없습니다: PNG로 저장하세요', models_mesh_static='{name} 부분에는 뼈가 없어 움직이지 않습니다',
               models_fbx_old='아주 오래된 FBX입니다: FBX 2014 이상으로 다시 내보내세요', models_fbx_empty='3D 모델이 들어 있지 않습니다'),
    'zh-CN': dict(models_tex_missing='找不到贴图 {name}（请放在模型旁边）', models_tex_bad='无法读取贴图 {name}：请另存为 PNG', models_mesh_static='部件 {name} 没有骨骼，所以不会动',
               models_fbx_old='这是很旧的 FBX：请重新导出为 FBX 2014 或更新版本', models_fbx_empty='里面没有3D模型'),
    'zh-TW': dict(models_tex_missing='找不到貼圖 {name}（請放在模型旁邊）', models_tex_bad='無法讀取貼圖 {name}：請另存為 PNG', models_mesh_static='部件 {name} 沒有骨骼，所以不會動',
               models_fbx_old='這是很舊的 FBX：請重新匯出為 FBX 2014 或更新版本', models_fbx_empty='裡面沒有3D模型'),
}
for _l, _d in _MODELS_FBX_NOTES.items():
    S[_l].update(_d)

# custom animations (idle, walk, run) per character
_MODELS_ANIMS = {
    "en": dict(models_anims_title="Animations", models_anims_desc="Give a character your own idle, walk or run animation. Put the file (.fbx or .glb, for example from Mixamo) in the “animations” folder. Any human-shaped animation works, with the game's models and with yours.", models_anims_open="Open animations folder", models_anims_none="No animations yet. Add files to the folder and press Reload.", models_anim_idle="Idle", models_anim_walk="Walk", models_anim_run="Run", models_anim_game="Game default"),
    "es": dict(models_anims_title="Animaciones", models_anims_desc="Ponle a un personaje tu propia animación de reposo, andar o correr. Deja el archivo (.fbx o .glb, por ejemplo de Mixamo) en la carpeta “animations”. Vale cualquier animación con forma humana, con los modelos del juego y con los tuyos.", models_anims_open="Abrir carpeta de animaciones", models_anims_none="Aún no hay animaciones. Añade archivos a la carpeta y pulsa Recargar.", models_anim_idle="Reposo", models_anim_walk="Andar", models_anim_run="Correr", models_anim_game="La del juego"),
    "fr": dict(models_anims_title="Animations", models_anims_desc="Donnez à un personnage votre propre animation de repos, de marche ou de course. Placez le fichier (.fbx ou .glb, par ex. de Mixamo) dans le dossier « animations ». Toute animation de forme humaine convient, avec les modèles du jeu et les vôtres.", models_anims_open="Ouvrir le dossier des animations", models_anims_none="Aucune animation pour l'instant. Ajoutez des fichiers au dossier et cliquez sur Actualiser.", models_anim_idle="Repos", models_anim_walk="Marche", models_anim_run="Course", models_anim_game="Celle du jeu"),
    "it": dict(models_anims_title="Animazioni", models_anims_desc="Dai a un personaggio una tua animazione di riposo, camminata o corsa. Metti il file (.fbx o .glb, ad es. da Mixamo) nella cartella “animations”. Va bene qualsiasi animazione di forma umana, con i modelli del gioco e con i tuoi.", models_anims_open="Apri cartella delle animazioni", models_anims_none="Non ci sono ancora animazioni. Aggiungi file alla cartella e premi Ricarica.", models_anim_idle="Riposo", models_anim_walk="Camminata", models_anim_run="Corsa", models_anim_game="Quella del gioco"),
    "de": dict(models_anims_title="Animationen", models_anims_desc="Gib einer Figur eine eigene Animation zum Stehen, Gehen oder Laufen. Lege die Datei (.fbx oder .glb, z. B. von Mixamo) in den Ordner „animations“. Jede menschenförmige Animation geht, mit den Modellen des Spiels und mit deinen.", models_anims_open="Animationsordner öffnen", models_anims_none="Noch keine Animationen. Lege Dateien in den Ordner und klicke auf „Neu laden“.", models_anim_idle="Stehen", models_anim_walk="Gehen", models_anim_run="Laufen", models_anim_game="Die des Spiels"),
    "pt": dict(models_anims_title="Animações", models_anims_desc="Dê a um personagem sua própria animação de repouso, andar ou correr. Coloque o arquivo (.fbx ou .glb, por exemplo do Mixamo) na pasta “animations”. Qualquer animação com forma humana serve, com os modelos do jogo e com os seus.", models_anims_open="Abrir pasta de animações", models_anims_none="Ainda não há animações. Adicione arquivos à pasta e clique em Recarregar.", models_anim_idle="Repouso", models_anim_walk="Andar", models_anim_run="Correr", models_anim_game="A do jogo"),
    "ru": dict(models_anims_title="Анимации", models_anims_desc="Дайте персонажу свою анимацию покоя, ходьбы или бега. Положите файл (.fbx или .glb, например из Mixamo) в папку «animations». Подойдёт любая анимация человека — и с моделями игры, и с вашими.", models_anims_open="Открыть папку анимаций", models_anims_none="Анимаций пока нет. Добавьте файлы в папку и нажмите «Обновить».", models_anim_idle="Стойка", models_anim_walk="Ходьба", models_anim_run="Бег", models_anim_game="Из игры"),
    "ja": dict(models_anims_title="アニメーション", models_anims_desc="キャラクターに自分の待機・歩き・走りのアニメーションを付けられます。ファイル（.fbx か .glb、例えば Mixamo のもの）を「animations」フォルダーに入れてください。人型のアニメーションなら何でも、ゲームのモデルにも自分のモデルにも使えます。", models_anims_open="アニメーションフォルダーを開く", models_anims_none="まだアニメーションがありません。フォルダーにファイルを入れて「再読み込み」を押してください。", models_anim_idle="待機", models_anim_walk="歩き", models_anim_run="走り", models_anim_game="ゲームのもの"),
    "ko": dict(models_anims_title="애니메이션", models_anims_desc="캐릭터에 나만의 대기, 걷기, 달리기 애니메이션을 넣으세요. 파일(.fbx 또는 .glb, 예: Mixamo)을 “animations” 폴더에 넣으면 됩니다. 사람 형태의 애니메이션이면 무엇이든 게임 모델과 내 모델 모두에서 작동합니다.", models_anims_open="애니메이션 폴더 열기", models_anims_none="아직 애니메이션이 없습니다. 폴더에 파일을 넣고 “새로고침”을 누르세요.", models_anim_idle="대기", models_anim_walk="걷기", models_anim_run="달리기", models_anim_game="게임 기본"),
    "zh-CN": dict(models_anims_title="动画", models_anims_desc="给角色换上你自己的待机、行走或奔跑动画。把文件（.fbx 或 .glb，例如来自 Mixamo）放进“animations”文件夹。任何人形动画都可以，游戏模型和你的模型都适用。", models_anims_open="打开动画文件夹", models_anims_none="还没有动画。把文件放进文件夹，然后点击“重新加载”。", models_anim_idle="待机", models_anim_walk="行走", models_anim_run="奔跑", models_anim_game="游戏原版"),
    "zh-TW": dict(models_anims_title="動畫", models_anims_desc="給角色換上你自己的待機、行走或奔跑動畫。把檔案（.fbx 或 .glb，例如來自 Mixamo）放進「animations」資料夾。任何人形動畫都可以，遊戲模型和你的模型都適用。", models_anims_open="開啟動畫資料夾", models_anims_none="還沒有動畫。把檔案放進資料夾，然後點選「重新載入」。", models_anim_idle="待機", models_anim_walk="行走", models_anim_run="奔跑", models_anim_game="遊戲原版"),
}
for _l, _d in _MODELS_ANIMS.items():
    S[_l].update(_d)

# 3D models and animations shared with the room (like the stamps)
_MODELS_SYNC = {
    "en": dict(models_offer_failed="✗ Your 3D models didn't reach the server (the host may have hot reload off): the other players won't see them.",
               models_room_entry="3D models and animations", models_room_count="{models} {models:model|models} · {anims} {anims:animation|animations} · {mb} MB",
               models_download_failed="Couldn't download the room's 3D models ({err}).", models_upload_failed="Couldn't send your 3D models ({err}).",
               models_desc="Make a character look and move like another one, or use your own model. Everyone in a room sees everyone's changes. If two players change the same character, the one who joined first counts. The 2D portraits don't change.",
               models_chars_title="Characters", models_rulers_desc="Their model shows in the main menu, during matches and on the result screen. Everywhere else they look like the originals. If the model has facial expressions, it copies the original's in 3D scenes."),
    "es": dict(models_offer_failed="✗ Tus modelos 3D no han llegado al servidor (puede que el anfitrión tenga la recarga en caliente desactivada): los demás jugadores no los verán.",
               models_room_entry="Modelos 3D y animaciones", models_room_count="{models} {models:modelo|modelos} · {anims} {anims:animación|animaciones} · {mb} MB",
               models_download_failed="No he podido descargar los modelos 3D de la sala ({err}).", models_upload_failed="No he podido enviar tus modelos 3D ({err}).",
               models_desc="Haz que un personaje se vea y se mueva como otro, o usa tu propio modelo. En una sala, todos ven los cambios de todos. Si dos jugadores cambian el mismo personaje, cuenta el de quien entró antes. Los retratos 2D no cambian.",
               models_chars_title="Personajes", models_rulers_desc="Su modelo se ve en el menú principal, durante las partidas y en la pantalla de resultados. En lo demás se ven como los originales. Si el modelo tiene expresiones faciales, copia las del original en las escenas 3D."),
    "fr": dict(models_offer_failed="✗ Vos modèles 3D ne sont pas arrivés au serveur (l'hôte a peut-être désactivé le rechargement à chaud) : les autres joueurs ne les verront pas.",
               models_room_entry="Modèles 3D et animations", models_room_count="{models} {models:modèle|modèles} · {anims} {anims:animation|animations} · {mb} Mo",
               models_download_failed="Impossible de télécharger les modèles 3D du salon ({err}).", models_upload_failed="Impossible d'envoyer vos modèles 3D ({err}).",
               models_desc="Donnez à un personnage l'apparence et les mouvements d'un autre, ou utilisez votre propre modèle. Dans un salon, tout le monde voit les changements de tous. Si deux joueurs changent le même personnage, le premier arrivé l'emporte. Les portraits 2D ne changent pas.",
               models_chars_title="Personnages", models_rulers_desc="Leur modèle apparaît dans le menu principal, pendant les parties et sur l'écran des résultats. Partout ailleurs, ils gardent leur apparence d'origine. Si le modèle a des expressions faciales, il reprend celles de l'original dans les scènes 3D."),
    "it": dict(models_offer_failed="✗ I tuoi modelli 3D non sono arrivati al server (forse l'host ha la ricarica a caldo disattivata): gli altri giocatori non li vedranno.",
               models_room_entry="Modelli 3D e animazioni", models_room_count="{models} {models:modello|modelli} · {anims} {anims:animazione|animazioni} · {mb} MB",
               models_download_failed="Impossibile scaricare i modelli 3D della stanza ({err}).", models_upload_failed="Impossibile inviare i tuoi modelli 3D ({err}).",
               models_desc="Dai a un personaggio l'aspetto e i movimenti di un altro, o usa un tuo modello. In una stanza tutti vedono le modifiche di tutti. Se due giocatori cambiano lo stesso personaggio, vale quella di chi è entrato prima. I ritratti 2D non cambiano.",
               models_chars_title="Personaggi", models_rulers_desc="Il loro modello si vede nel menu principale, durante le partite e nella schermata dei risultati. Altrove restano come gli originali. Se il modello ha espressioni facciali, copia quelle dell'originale nelle scene 3D."),
    "de": dict(models_offer_failed="✗ Deine 3D-Modelle sind nicht auf dem Server angekommen (der Host hat Hot Reload vielleicht aus): Die anderen Spieler sehen sie nicht.",
               models_room_entry="3D-Modelle und Animationen", models_room_count="{models} {models:Modell|Modelle} · {anims} {anims:Animation|Animationen} · {mb} MB",
               models_download_failed="Die 3D-Modelle des Raums konnten nicht geladen werden ({err}).", models_upload_failed="Deine 3D-Modelle konnten nicht gesendet werden ({err}).",
               models_desc="Lass eine Figur aussehen und sich bewegen wie eine andere, oder nimm dein eigenes Modell. In einem Raum sehen alle die Änderungen von allen. Ändern zwei Spieler dieselbe Figur, zählt, wer zuerst da war. Die 2D-Porträts ändern sich nicht.",
               models_chars_title="Figuren", models_rulers_desc="Ihr Modell ist im Hauptmenü, während der Spiele und auf dem Ergebnisbildschirm zu sehen. Überall sonst sehen sie aus wie die Originale. Hat das Modell Gesichtsausdrücke, übernimmt es in 3D-Szenen die des Originals."),
    "pt": dict(models_offer_failed="✗ Seus modelos 3D não chegaram ao servidor (talvez o host esteja com a recarga instantânea desligada): os outros jogadores não vão vê-los.",
               models_room_entry="Modelos 3D e animações", models_room_count="{models} {models:modelo|modelos} · {anims} {anims:animação|animações} · {mb} MB",
               models_download_failed="Não foi possível baixar os modelos 3D da sala ({err}).", models_upload_failed="Não foi possível enviar seus modelos 3D ({err}).",
               models_desc="Faça um personagem ter a aparência e os movimentos de outro, ou use um modelo seu. Em uma sala, todos veem as mudanças de todos. Se dois jogadores mudam o mesmo personagem, vale a de quem entrou primeiro. Os retratos 2D não mudam.",
               models_chars_title="Personagens", models_rulers_desc="O modelo deles aparece no menu principal, durante as partidas e na tela de resultados. No resto, eles ficam como os originais. Se o modelo tiver expressões faciais, ele copia as do original nas cenas 3D."),
    "ru": dict(models_offer_failed="✗ Ваши 3D-модели не попали на сервер (возможно, у организатора выключена горячая перезагрузка): другие игроки их не увидят.",
               models_room_entry="3D-модели и анимации", models_room_count="моделей: {models} · анимаций: {anims} · {mb} МБ",
               models_download_failed="Не удалось загрузить 3D-модели комнаты ({err}).", models_upload_failed="Не удалось отправить ваши 3D-модели ({err}).",
               models_desc="Сделайте так, чтобы персонаж выглядел и двигался как другой, или возьмите свою модель. В комнате все видят изменения всех. Если двое меняют одного персонажа, действует выбор того, кто вошёл раньше. 2D-портреты не меняются.",
               models_chars_title="Персонажи", models_rulers_desc="Их модель видна в главном меню, во время партий и на экране результатов. В остальных местах они выглядят как оригиналы. Если у модели есть выражения лица, в 3D-сценах она повторяет мимику оригинала."),
    "ja": dict(models_offer_failed="✗ あなたの3Dモデルがサーバーに届きませんでした（オーナーのホットリロードがオフかもしれません）。ほかのプレイヤーには表示されません。",
               models_room_entry="3Dモデルとアニメーション", models_room_count="モデル {models} 個 · アニメーション {anims} 個 · {mb} MB",
               models_download_failed="ルームの3Dモデルをダウンロードできませんでした（{err}）。", models_upload_failed="あなたの3Dモデルを送信できませんでした（{err}）。",
               models_desc="キャラクターの見た目と動きを別のキャラクターに変えたり、自分のモデルを使ったりできます。ルームでは全員の変更が全員に表示されます。2人が同じキャラクターを変えた場合は、先に入った人のものになります。2Dの顔アイコンは変わりません。",
               models_chars_title="キャラクター", models_rulers_desc="2人のモデルは、メインメニュー、対戦中、結果画面に表示されます。それ以外では元の姿のままです。モデルに表情があれば、3Dシーンで元のキャラクターの表情をまねします。"),
    "ko": dict(models_offer_failed="✗ 내 3D 모델이 서버에 들어가지 못했습니다(방장의 실시간 반영이 꺼져 있을 수 있습니다): 다른 플레이어에게는 보이지 않습니다.",
               models_room_entry="3D 모델과 애니메이션", models_room_count="모델 {models}개 · 애니메이션 {anims}개 · {mb} MB",
               models_download_failed="방의 3D 모델을 내려받지 못했습니다({err}).", models_upload_failed="내 3D 모델을 보내지 못했습니다({err}).",
               models_desc="캐릭터의 모습과 움직임을 다른 캐릭터처럼 바꾸거나 내 모델을 쓰세요. 방에서는 모두의 변경 사항이 모두에게 보입니다. 두 사람이 같은 캐릭터를 바꾸면 먼저 들어온 사람의 것이 적용됩니다. 2D 초상화는 바뀌지 않습니다.",
               models_chars_title="캐릭터", models_rulers_desc="두 사람의 모델은 메인 메뉴, 대전 중, 결과 화면에 나옵니다. 그 밖의 곳에서는 원래 모습 그대로입니다. 모델에 표정이 있으면 3D 장면에서 원래 캐릭터의 표정을 따라 합니다."),
    "zh-CN": dict(models_offer_failed="✗ 你的 3D 模型没有到达服务器（房主可能关闭了热重载）：其他玩家看不到它们。",
               models_room_entry="3D 模型和动画", models_room_count="{models} 个模型 · {anims} 个动画 · {mb} MB",
               models_download_failed="无法下载房间的 3D 模型（{err}）。", models_upload_failed="无法发送你的 3D 模型（{err}）。",
               models_desc="让角色的外观和动作变成另一个角色，或使用你自己的模型。在房间里，所有人都能看到大家的更改。如果两人改了同一个角色，以先进入的人为准。2D 肖像不会改变。",
               models_chars_title="角色", models_rulers_desc="他们的模型会出现在主菜单、对战中和结果画面。其他地方仍是原来的样子。如果模型带有表情，在 3D 场景中会模仿原角色的表情。"),
    "zh-TW": dict(models_offer_failed="✗ 你的 3D 模型沒有到達伺服器（房主可能關閉了熱重載）：其他玩家看不到它們。",
               models_room_entry="3D 模型與動畫", models_room_count="{models} 個模型 · {anims} 個動畫 · {mb} MB",
               models_download_failed="無法下載房間的 3D 模型（{err}）。", models_upload_failed="無法傳送你的 3D 模型（{err}）。",
               models_desc="讓角色的外觀和動作變成另一個角色，或使用你自己的模型。在房間裡，所有人都看得到大家的變更。如果兩人改了同一個角色，以先進入的人為準。2D 肖像不會改變。",
               models_chars_title="角色", models_rulers_desc="他們的模型會出現在主選單、對戰中和結果畫面。其他地方仍是原來的樣子。如果模型帶有表情，在 3D 場景中會模仿原角色的表情。"),
}
for _l, _d in _MODELS_SYNC.items():
    S[_l].update(_d)

# The switch for the other players' models (Mods > Models)
_MODELS_OTHERS = {
    "en": dict(models_others_title="Other players' models",
               models_others_desc="Turn this off to see the original characters instead of other players' models. Your own models still show, for you and for them."),
    "es": dict(models_others_title="Modelos de los demás jugadores",
               models_others_desc="Desactívalo para ver a los personajes originales en lugar de los modelos de los demás. Los tuyos se siguen viendo, tanto para ti como para ellos."),
    "fr": dict(models_others_title="Modèles des autres joueurs",
               models_others_desc="Désactivez ceci pour voir les personnages d'origine au lieu des modèles des autres joueurs. Les vôtres restent visibles, pour vous comme pour eux."),
    "it": dict(models_others_title="Modelli degli altri giocatori",
               models_others_desc="Disattivalo per vedere i personaggi originali al posto dei modelli degli altri giocatori. I tuoi si vedono comunque, sia per te che per loro."),
    "de": dict(models_others_title="Modelle der anderen Spieler",
               models_others_desc="Schalte das aus, um statt der Modelle anderer Spieler die Originalfiguren zu sehen. Deine eigenen sind weiterhin zu sehen, für dich und für sie."),
    "pt": dict(models_others_title="Modelos dos outros jogadores",
               models_others_desc="Desative para ver os personagens originais em vez dos modelos dos outros jogadores. Os seus continuam aparecendo, para você e para eles."),
    "ru": dict(models_others_title="Модели других игроков",
               models_others_desc="Выключите, чтобы вместо моделей других игроков видеть исходных персонажей. Ваши модели по-прежнему видны и вам, и им."),
    "ja": dict(models_others_title="他のプレイヤーのモデル",
               models_others_desc="オフにすると、他のプレイヤーのモデルの代わりに元のキャラクターが表示されます。自分のモデルは、自分にも相手にも表示されます。"),
    "ko": dict(models_others_title="다른 플레이어의 모델",
               models_others_desc="끄면 다른 플레이어의 모델 대신 원래 캐릭터가 보입니다. 내 모델은 나와 다른 플레이어 모두에게 계속 보입니다."),
    "zh-CN": dict(models_others_title="其他玩家的模型",
               models_others_desc="关闭后，会显示原来的角色，而不是其他玩家的模型。你自己的模型仍然显示，你和他们都能看到。"),
    "zh-TW": dict(models_others_title="其他玩家的模型",
               models_others_desc="關閉後，會顯示原來的角色，而不是其他玩家的模型。你自己的模型仍會顯示，你和他們都看得到。"),
}
for _l, _d in _MODELS_OTHERS.items():
    S[_l].update(_d)

# new characters (slots) and Character Selection
_CHARS = {
    "en": dict(chars_title="New characters", chars_desc="Add characters without replacing anyone. They can appear in any match, with the same chance as the originals. Choose who can appear with “Character Selection” in the game's waiting room. To replace a character instead, use the “Characters” list.",
               chars_plays_hint="In a match it takes a character's place and plays just like them.",
               chars_add="Add character", chars_edit="Edit", chars_images_open="Open images folder",
               chars_none="No new characters yet.", chars_name="Name", chars_name_keep="(same name as the character whose place it takes)",
               chars_model="3D model", chars_role="Type", chars_role_pawn="Character",
               chars_image="Image (portraits)", chars_image_none="Generate from the model", chars_anims="Animations",
               chars_talk="Lines", chars_talk_hint="Only fill in the lines you want to change. The rest stay the same as the character whose place it takes.",
               chars_talk_keep="(keeps the original line)", chars_active_on="On: it can appear in matches, and it's shared with the rooms you join or host.", chars_active_off="Off: it never appears and isn't shared.", chars_need_model="Choose a 3D model from the models folder.",
               chars_has_anims="custom animations", chars_has_talk="{n} {n:line|lines}", chars_has_image="image", roster_saved="Character Selection saved."),
    "es": dict(chars_title="Personajes nuevos", chars_desc="Añade personajes sin sustituir a nadie. Pueden salir en cualquier partida, con la misma probabilidad que los originales. Elige quién puede salir con la “Selección de personajes” de la sala de espera del juego. Para sustituir a un personaje, usa la lista “Personajes”.",
               chars_plays_hint="En la partida ocupa el sitio de un personaje y juega igual que él.",
               chars_add="Añadir personaje", chars_edit="Editar", chars_images_open="Abrir carpeta de imágenes",
               chars_none="Aún no hay personajes nuevos.", chars_name="Nombre", chars_name_keep="(se queda el del sitio que ocupe)",
               chars_model="Modelo 3D", chars_role="Tipo", chars_role_pawn="Personaje",
               chars_image="Imagen (retratos)", chars_image_none="Sacarla del modelo", chars_anims="Animaciones",
               chars_talk="Frases", chars_talk_hint="Escribe solo las frases que quieras cambiar. Las demás son las del personaje cuyo sitio ocupa.",
               chars_talk_keep="(se queda la frase original)", chars_active_on="Activado: puede salir en las partidas y se comparte con las salas en las que entras o que creas.", chars_active_off="Desactivado: no sale nunca y no se comparte.", chars_need_model="Elige un modelo 3D de la carpeta de modelos.",
               chars_has_anims="animaciones propias", chars_has_talk="{n} {n:frase|frases}", chars_has_image="imagen", roster_saved="Selección de personajes guardada."),
    "fr": dict(chars_title="Nouveaux personnages", chars_desc="Ajoutez des personnages sans remplacer personne. Ils peuvent apparaître dans toutes les parties, avec la même chance que les originaux. Choisissez qui peut apparaître avec la « Sélection des personnages » du salon d'attente du jeu. Pour remplacer un personnage, utilisez la liste « Personnages ».",
               chars_plays_hint="En partie, il prend la place d'un personnage et joue exactement comme lui.",
               chars_add="Ajouter un personnage", chars_edit="Modifier", chars_images_open="Ouvrir le dossier des images",
               chars_none="Aucun nouveau personnage pour l'instant.", chars_name="Nom", chars_name_keep="(garde le nom de la place prise)",
               chars_model="Modèle 3D", chars_role="Type", chars_role_pawn="Personnage",
               chars_image="Image (portraits)", chars_image_none="La tirer du modèle", chars_anims="Animations",
               chars_talk="Répliques", chars_talk_hint="N'écrivez que les répliques à changer. Les autres restent celles du personnage dont il prend la place.",
               chars_talk_keep="(garde la réplique d'origine)", chars_active_on="Activé : il peut apparaître en partie et il est partagé avec les salons que vous rejoignez ou créez.", chars_active_off="Désactivé : il n'apparaît jamais et n'est pas partagé.", chars_need_model="Choisissez un modèle 3D du dossier des modèles.",
               chars_has_anims="animations propres", chars_has_talk="{n} {n:réplique|répliques}", chars_has_image="image", roster_saved="Sélection des personnages enregistrée."),
    "it": dict(chars_title="Nuovi personaggi", chars_desc="Aggiungi personaggi senza sostituire nessuno. Possono comparire in ogni partita, con la stessa probabilità degli originali. Scegli chi può comparire con la “Selezione dei personaggi” nella sala d'attesa del gioco. Per sostituire un personaggio, usa l'elenco “Personaggi”.",
               chars_plays_hint="In partita prende il posto di un personaggio e gioca proprio come lui.",
               chars_add="Aggiungi personaggio", chars_edit="Modifica", chars_images_open="Apri cartella delle immagini",
               chars_none="Ancora nessun nuovo personaggio.", chars_name="Nome", chars_name_keep="(resta quello del posto che occupa)",
               chars_model="Modello 3D", chars_role="Tipo", chars_role_pawn="Personaggio",
               chars_image="Immagine (ritratti)", chars_image_none="Ricavarla dal modello", chars_anims="Animazioni",
               chars_talk="Battute", chars_talk_hint="Scrivi solo le battute da cambiare. Le altre restano quelle del personaggio di cui prende il posto.",
               chars_talk_keep="(resta la battuta originale)", chars_active_on="Attivo: può comparire nelle partite ed è condiviso con le stanze in cui entri o che crei.", chars_active_off="Disattivato: non compare mai e non è condiviso.", chars_need_model="Scegli un modello 3D dalla cartella dei modelli.",
               chars_has_anims="animazioni proprie", chars_has_talk="{n} {n:battuta|battute}", chars_has_image="immagine", roster_saved="Selezione dei personaggi salvata."),
    "de": dict(chars_title="Neue Figuren", chars_desc="Füge Figuren hinzu, ohne jemanden zu ersetzen. Sie können in jedem Spiel vorkommen, mit derselben Chance wie die Originale. Wer vorkommen kann, wählst du mit der „Figurenauswahl“ im Warteraum des Spiels. Um eine Figur zu ersetzen, nimm die Liste „Figuren“.",
               chars_plays_hint="Im Spiel nimmt sie den Platz einer Figur ein und spielt genau wie diese.",
               chars_add="Figur hinzufügen", chars_edit="Bearbeiten", chars_images_open="Bilderordner öffnen",
               chars_none="Noch keine neuen Figuren.", chars_name="Name", chars_name_keep="(behält den Namen des Platzes)",
               chars_model="3D-Modell", chars_role="Typ", chars_role_pawn="Figur",
               chars_image="Bild (Porträts)", chars_image_none="Aus dem Modell erzeugen", chars_anims="Animationen",
               chars_talk="Sätze", chars_talk_hint="Schreib nur die Sätze, die du ändern willst. Der Rest bleibt wie bei der Figur, deren Platz sie einnimmt.",
               chars_talk_keep="(behält den Originalsatz)", chars_active_on="An: kann in Spielen vorkommen und wird mit den Räumen geteilt, denen du beitrittst oder die du erstellst.", chars_active_off="Aus: kommt nie vor und wird nicht geteilt.", chars_need_model="Wähle ein 3D-Modell aus dem Modellordner.",
               chars_has_anims="eigene Animationen", chars_has_talk="{n} {n:Satz|Sätze}", chars_has_image="Bild", roster_saved="Figurenauswahl gespeichert."),
    "pt": dict(chars_title="Novos personagens", chars_desc="Adicione personagens sem substituir ninguém. Eles podem aparecer em qualquer partida, com a mesma chance dos originais. Escolha quem pode aparecer com a “Seleção de personagens” na sala de espera do jogo. Para substituir um personagem, use a lista “Personagens”.",
               chars_plays_hint="Na partida ele ocupa o lugar de um personagem e joga igual a ele.",
               chars_add="Adicionar personagem", chars_edit="Editar", chars_images_open="Abrir pasta de imagens",
               chars_none="Ainda não há novos personagens.", chars_name="Nome", chars_name_keep="(fica o do lugar que ocupar)",
               chars_model="Modelo 3D", chars_role="Tipo", chars_role_pawn="Personagem",
               chars_image="Imagem (retratos)", chars_image_none="Tirar do modelo", chars_anims="Animações",
               chars_talk="Falas", chars_talk_hint="Escreva só as falas que quer mudar. As outras são as do personagem cujo lugar ele ocupa.",
               chars_talk_keep="(fica a fala original)", chars_active_on="Ativado: pode aparecer nas partidas e é compartilhado com as salas em que você entra ou que cria.", chars_active_off="Desativado: nunca aparece e não é compartilhado.", chars_need_model="Escolha um modelo 3D da pasta de modelos.",
               chars_has_anims="animações próprias", chars_has_talk="{n} {n:fala|falas}", chars_has_image="imagem", roster_saved="Seleção de personagens salva."),
    "ru": dict(chars_title="Новые персонажи", chars_desc="Добавляйте персонажей, никого не заменяя. Они могут появиться в любой партии с тем же шансом, что и оригиналы. Кто может появиться, выбирается в «Выборе персонажей» в комнате ожидания игры. Чтобы заменить персонажа, используйте список «Персонажи».",
               chars_plays_hint="В партии он занимает место одного из персонажей и играет точно так же.",
               chars_add="Добавить персонажа", chars_edit="Изменить", chars_images_open="Открыть папку изображений",
               chars_none="Новых персонажей пока нет.", chars_name="Имя", chars_name_keep="(остаётся имя занятого места)",
               chars_model="3D-модель", chars_role="Тип", chars_role_pawn="Персонаж",
               chars_image="Изображение (портреты)", chars_image_none="Сделать из модели", chars_anims="Анимации",
               chars_talk="Реплики", chars_talk_hint="Пишите только те реплики, которые хотите изменить. Остальные будут как у персонажа, чьё место он занимает.",
               chars_talk_keep="(остаётся исходная реплика)", chars_active_on="Вкл.: может появиться в партии и передаётся в комнаты, в которые вы входите или которые создаёте.", chars_active_off="Выкл.: никогда не появляется и никому не передаётся.", chars_need_model="Выберите 3D-модель из папки моделей.",
               chars_has_anims="свои анимации", chars_has_talk="реплик: {n}", chars_has_image="изображение", roster_saved="Выбор персонажей сохранён."),
    "ja": dict(chars_title="新キャラクター", chars_desc="誰も置き換えずにキャラクターを追加できます。どの対戦にも、オリジナルと同じ確率で登場します。登場できるキャラクターは、ゲームの待機ルームの「キャラクター選択」で選べます。置き換えたいときは「キャラクター」のリストを使ってください。",
               chars_plays_hint="対戦ではキャラクター1人の代わりに入り、そのキャラクターと同じようにプレイします。",
               chars_add="キャラクターを追加", chars_edit="編集", chars_images_open="画像フォルダーを開く",
               chars_none="新キャラクターはまだいません。", chars_name="名前", chars_name_keep="（入った枠の名前のまま）",
               chars_model="3Dモデル", chars_role="種類", chars_role_pawn="キャラクター",
               chars_image="画像（顔アイコン）", chars_image_none="モデルから作る", chars_anims="アニメーション",
               chars_talk="セリフ", chars_talk_hint="変えたいセリフだけ書いてください。残りは、代わりに入ったキャラクターのセリフのままです。",
               chars_talk_keep="（元のセリフのまま）", chars_active_on="オン：対戦に登場することがあり、参加・作成するルームに共有されます。", chars_active_off="オフ：登場せず、共有もされません。", chars_need_model="モデルフォルダーの3Dモデルを選んでください。",
               chars_has_anims="独自アニメーション", chars_has_talk="セリフ {n} 件", chars_has_image="画像", roster_saved="キャラクター選択を保存しました。"),
    "ko": dict(chars_title="새 캐릭터", chars_desc="아무도 대체하지 않고 캐릭터를 추가합니다. 어느 대전에든 원래 캐릭터와 같은 확률로 나올 수 있습니다. 누가 나올 수 있는지는 게임 대기실의 “캐릭터 선택”에서 고르세요. 캐릭터를 대체하려면 “캐릭터” 목록을 쓰세요.",
               chars_plays_hint="대전에서 한 캐릭터의 자리를 대신하며, 그 캐릭터와 똑같이 플레이합니다.",
               chars_add="캐릭터 추가", chars_edit="편집", chars_images_open="이미지 폴더 열기",
               chars_none="아직 새 캐릭터가 없습니다.", chars_name="이름", chars_name_keep="(들어간 자리의 이름 유지)",
               chars_model="3D 모델", chars_role="종류", chars_role_pawn="캐릭터",
               chars_image="이미지(초상화)", chars_image_none="모델에서 만들기", chars_anims="애니메이션",
               chars_talk="대사", chars_talk_hint="바꾸고 싶은 대사만 쓰세요. 나머지는 자리를 대신한 캐릭터의 대사 그대로입니다.",
               chars_talk_keep="(원래 대사 유지)", chars_active_on="켜짐: 대전에 나올 수 있고, 참가하거나 만드는 방에 공유됩니다.", chars_active_off="꺼짐: 나오지 않고 공유되지 않습니다.", chars_need_model="모델 폴더의 3D 모델을 고르세요.",
               chars_has_anims="자체 애니메이션", chars_has_talk="대사 {n}개", chars_has_image="이미지", roster_saved="캐릭터 선택을 저장했습니다."),
    "zh-CN": dict(chars_title="新角色", chars_desc="添加角色，不替换任何人。他们可能出现在任何对战中，概率与原角色相同。在游戏等待室的“角色选择”中决定谁可以出场。想替换某个角色，请用“角色”列表。",
               chars_plays_hint="在对战中，它会代替一个角色，玩法与该角色完全相同。",
               chars_add="添加角色", chars_edit="编辑", chars_images_open="打开图片文件夹",
               chars_none="还没有新角色。", chars_name="名字", chars_name_keep="（沿用所占位置的名字）",
               chars_model="3D 模型", chars_role="类型", chars_role_pawn="角色",
               chars_image="图片（头像）", chars_image_none="从模型生成", chars_anims="动画",
               chars_talk="台词", chars_talk_hint="只写想改的台词。其余的沿用它所代替的角色的台词。",
               chars_talk_keep="（沿用原台词）", chars_active_on="已启用：可能在对战中出现，并会共享给你加入或创建的房间。", chars_active_off="已停用：不会出现，也不会共享。", chars_need_model="请从模型文件夹选择一个 3D 模型。",
               chars_has_anims="自带动画", chars_has_talk="{n} 句台词", chars_has_image="图片", roster_saved="角色选择已保存。"),
    "zh-TW": dict(chars_title="新角色", chars_desc="加入角色，不替換任何人。他們可能出現在任何對戰中，機率與原角色相同。在遊戲等待室的「角色選擇」中決定誰可以出場。想替換某個角色，請用「角色」清單。",
               chars_plays_hint="在對戰中，它會代替一個角色，玩法與該角色完全相同。",
               chars_add="新增角色", chars_edit="編輯", chars_images_open="開啟圖片資料夾",
               chars_none="還沒有新角色。", chars_name="名字", chars_name_keep="（沿用所佔位置的名字）",
               chars_model="3D 模型", chars_role="類型", chars_role_pawn="角色",
               chars_image="圖片（頭像）", chars_image_none="從模型產生", chars_anims="動畫",
               chars_talk="台詞", chars_talk_hint="只寫想改的台詞。其餘的沿用它所代替的角色的台詞。",
               chars_talk_keep="（沿用原台詞）", chars_active_on="已啟用：可能在對戰中出現，並會分享給你加入或建立的房間。", chars_active_off="已停用：不會出現，也不會分享。", chars_need_model="請從模型資料夾選擇一個 3D 模型。",
               chars_has_anims="自帶動畫", chars_has_talk="{n} 句台詞", chars_has_image="圖片", roster_saved="角色選擇已儲存。"),
}
for _l, _d in _CHARS.items():
    S[_l].update(_d)

# which game character a new character takes its animations from
_ANIMFROM = {
    "en": ("Animations of", "{n}'s animations", "Without your own animations, it moves like the character chosen in “Animations of”."),
    "es": ("Animaciones de", "animaciones de {n}", "Sin animaciones tuyas, se mueve como el personaje elegido en “Animaciones de”."),
    "fr": ("Animations de", "animations de {n}", "Sans vos propres animations, il bouge comme le personnage choisi dans « Animations de »."),
    "it": ("Animazioni di", "animazioni di {n}", "Senza animazioni tue, si muove come il personaggio scelto in “Animazioni di”."),
    "de": ("Animationen von", "Animationen von {n}", "Ohne eigene Animationen bewegt sie sich wie die Figur, die du bei „Animationen von“ gewählt hast."),
    "pt": ("Animações de", "animações de {n}", "Sem animações suas, ele se move como o personagem escolhido em “Animações de”."),
    "ru": ("Анимации от", "анимации: {n}", "Без ваших анимаций он двигается как персонаж, выбранный в «Анимации от»."),
    "ja": ("アニメーション元", "{n}のアニメーション", "自分のアニメーションがない場合は、「アニメーション元」で選んだキャラクターと同じ動きをします。"),
    "ko": ("애니메이션 원본", "{n}의 애니메이션", "내 애니메이션이 없으면 “애니메이션 원본”에서 고른 캐릭터처럼 움직입니다."),
    "zh-CN": ("动画来源", "{n}的动画", "没有你自己的动画时，它的动作和“动画来源”中选择的角色一样。"),
    "zh-TW": ("動畫來源", "{n}的動畫", "沒有你自己的動畫時，它的動作和「動畫來源」中選擇的角色一樣。"),
}
for _l, (_a, _b, _c) in _ANIMFROM.items():
    S[_l].update(chars_anim_from=_a, chars_anim_from_short=_b, chars_anims_hint=_c)

# dialogue images (per reaction and per line)
_TALKIMG = {
    "en": ("Image when worried", "Image when attacked", "In some lines, characters look worried (gas, danger, injured, hungry, dying) or attacked. Choose an image for each, or for single lines under “Lines”. Without one, the main image is used.", "worried", "attacked", "(main image)", "(image of its reaction)"),
    "es": ("Imagen preocupado", "Imagen atacado", "En algunas frases, los personajes ponen cara de preocupado (gas, peligro, herido, hambre, moribundo) o de atacado. Elige una imagen para cada una, o para frases sueltas en “Frases”. Si no, se usa la imagen principal.", "preocupado", "atacado", "(imagen principal)", "(imagen de su reacción)"),
    "fr": ("Image inquiet", "Image attaqué", "Dans certaines répliques, les personnages ont l'air inquiets (gaz, danger, blessé, faim, mourant) ou attaqués. Choisissez une image pour chaque cas, ou pour une seule réplique dans « Répliques ». Sinon, l'image principale est utilisée.", "inquiet", "attaqué", "(image principale)", "(image de sa réaction)"),
    "it": ("Immagine preoccupato", "Immagine attaccato", "In alcune battute i personaggi hanno un'aria preoccupata (gas, pericolo, ferito, fame, morente) o da attaccati. Scegli un'immagine per ciascun caso, o per singole battute in “Battute”. Altrimenti si usa l'immagine principale.", "preoccupato", "attaccato", "(immagine principale)", "(immagine della sua reazione)"),
    "de": ("Bild besorgt", "Bild angegriffen", "In manchen Sätzen sehen Figuren besorgt (Gas, Gefahr, verletzt, hungrig, sterbend) oder angegriffen aus. Wähle für jedes ein Bild oder für einzelne Sätze unter „Sätze“. Sonst wird das Hauptbild genutzt.", "besorgt", "angegriffen", "(Hauptbild)", "(Bild seiner Reaktion)"),
    "pt": ("Imagem preocupado", "Imagem atacado", "Em algumas falas, os personagens fazem cara de preocupado (gás, perigo, ferido, fome, morrendo) ou de atacado. Escolha uma imagem para cada uma, ou para falas avulsas em “Falas”. Sem ela, usa-se a imagem principal.", "preocupado", "atacado", "(imagem principal)", "(imagem da sua reação)"),
    "ru": ("Изображение: встревожен", "Изображение: под атакой", "В некоторых репликах персонажи выглядят встревоженными (газ, опасность, ранен, голоден, при смерти) или атакованными. Выберите изображение для каждого случая или для отдельных реплик в разделе «Реплики». Без него используется основное.", "встревожен", "под атакой", "(основное изображение)", "(изображение реакции)"),
    "ja": ("焦り顔の画像", "襲われた顔の画像", "一部のセリフでは、キャラクターが焦った顔（ガス・危険・負傷・空腹・瀕死）や襲われた顔になります。それぞれの画像を選べます。「セリフ」でセリフごとに選ぶこともできます。選ばなければメイン画像を使います。", "焦り", "襲われた", "（メイン画像）", "（表情の画像）"),
    "ko": ("걱정 표정 이미지", "공격받은 표정 이미지", "일부 대사에서 캐릭터는 걱정하는 얼굴(가스, 위험, 부상, 배고픔, 빈사)이나 공격받은 얼굴이 됩니다. 각각의 이미지를 고르거나 “대사”에서 대사별로 고르세요. 없으면 기본 이미지를 씁니다.", "걱정", "공격받음", "(기본 이미지)", "(표정 이미지)"),
    "zh-CN": ("担忧时的图片", "被袭击时的图片", "在部分台词里，角色会露出担忧（毒气、危险、受伤、饥饿、濒死）或被袭击的表情。可以分别选图片，也可以在“台词”里为单句选图片。不选则用主图片。", "担忧", "被袭击", "（主图片）", "（表情图片）"),
    "zh-TW": ("擔憂時的圖片", "被襲擊時的圖片", "在部分台詞裡，角色會露出擔憂（毒氣、危險、受傷、飢餓、瀕死）或被襲擊的表情。可以分別選圖片，也可以在「台詞」裡為單句選圖片。不選則用主圖片。", "擔憂", "被襲擊", "（主圖片）", "（表情圖片）"),
}
for _l, (_w, _a, _h, _rw, _ra, _m, _r) in _TALKIMG.items():
    S[_l].update(chars_img_worried=_w, chars_img_attacked=_a, chars_img_hint=_h, chars_react_worried=_rw,
                 chars_react_attacked=_ra, chars_img_main=_m, chars_img_by_react=_r)
# the line situations (our own description; not the game's text)
_TALK_LABELS = {
    "en": ["Breathes in gas", "Danger enters the room", "Breaks the fuse box", "Finds a secret passage", "Finds a note", "Finds a fuse box", "Can't carry more items", "Can't carry more weapons", "Picks up food", "Picks up medicine", "Picks up a weapon", "Alone with someone (both suspects)", "Alone with the villain", "Alone with the target", "Match starts", "Gets attacked", "Gets attacked on the last day", "Healed by someone else", "Repairs the fuse box", "Acts while dying", "Acts while hungry", "Acts while injured", "Walks into a dark room", "Uses a secret passage", "Gives food to someone", "Uses medicine on themselves", "Gives medicine to someone"],
    "es": ["Respira gas", "Un peligro ha entrado en la sala", "Rompe la caja de fusibles",
           "Descubre un pasadizo secreto", "Descubre una nota", "Descubre una caja de fusibles", "No puede llevar más objetos",
           "No puede llevar más armas", "Coge comida", "Coge un medicamento", "Coge un arma",
           "A solas con alguien (los dos sospechosos)", "A solas con el asesino", "A solas con el objetivo",
           "Empieza la partida", "Le atacan", "Le atacan el último día", "Otro le cura", "Arregla la caja de fusibles",
           "Actúa estando moribundo", "Actúa con hambre", "Actúa estando herido", "Entra en una sala a oscuras", "Usa un pasadizo secreto",
           "Da comida a alguien", "Se toma un medicamento", "Da un medicamento a alguien"],
    "fr": ["Respire du gaz", "Un danger entre dans la salle", "Casse la boîte à fusibles", "Trouve un passage secret", "Trouve une note", "Trouve une boîte à fusibles", "Ne peut pas porter plus d'objets", "Ne peut pas porter plus d'armes", "Ramasse de la nourriture", "Ramasse un médicament", "Ramasse une arme", "Seul avec quelqu'un (tous deux suspects)", "Seul avec l'assassin", "Seul avec la cible", "Début de la partie", "Se fait attaquer", "Se fait attaquer le dernier jour", "Soigné par quelqu'un d'autre", "Répare la boîte à fusibles", "Agit en étant mourant", "Agit en ayant faim", "Agit en étant blessé", "Entre dans une salle plongée dans le noir", "Utilise un passage secret", "Donne de la nourriture à quelqu'un", "Prend un médicament", "Donne un médicament à quelqu'un"],
    "it": ["Respira gas", "Un pericolo entra nella stanza", "Rompe la scatola dei fusibili", "Trova un passaggio segreto", "Trova un biglietto", "Trova una scatola dei fusibili", "Non può portare altri oggetti", "Non può portare altre armi", "Raccoglie cibo", "Raccoglie una medicina", "Raccoglie un'arma", "Solo con qualcuno (entrambi sospettati)", "Solo con l'aggressore", "Solo con il bersaglio", "Inizio della partita", "Viene attaccato", "Viene attaccato l'ultimo giorno", "Curato da qualcun altro", "Ripara la scatola dei fusibili", "Agisce mentre sta morendo", "Agisce affamato", "Agisce ferito", "Entra in una stanza al buio", "Usa un passaggio segreto", "Dà cibo a qualcuno", "Prende una medicina", "Dà una medicina a qualcuno"],
    "de": ["Atmet Gas ein", "Eine Gefahr dringt in den Raum ein", "Zerstört den Sicherungskasten", "Entdeckt einen Geheimgang", "Entdeckt eine Notiz", "Entdeckt einen Sicherungskasten", "Kann keine Gegenstände mehr tragen", "Kann keine Waffen mehr tragen", "Hebt Essen auf", "Hebt Medizin auf", "Hebt eine Waffe auf", "Allein mit jemandem (beide verdächtig)", "Allein mit dem Schurken", "Allein mit dem Ziel", "Spielbeginn", "Wird angegriffen", "Wird am letzten Tag angegriffen", "Von jemand anderem geheilt", "Repariert den Sicherungskasten", "Handelt im Sterben", "Handelt hungrig", "Handelt verletzt", "Betritt einen dunklen Raum", "Benutzt einen Geheimgang", "Gibt jemandem Essen", "Nimmt Medizin", "Gibt jemandem Medizin"],
    "pt": ["Respira gás", "Um perigo entra na sala", "Quebra a caixa de fusíveis", "Descobre uma passagem secreta", "Descobre um bilhete", "Descobre uma caixa de fusíveis", "Não consegue carregar mais itens", "Não consegue carregar mais armas", "Pega comida", "Pega um remédio", "Pega uma arma", "Sozinho com alguém (ambos suspeitos)", "Sozinho com o assassino", "Sozinho com o alvo", "Início da partida", "É atacado", "É atacado no último dia", "Curado por outra pessoa", "Conserta a caixa de fusíveis", "Age enquanto está morrendo", "Age com fome", "Age ferido", "Entra em uma sala escura", "Usa uma passagem secreta", "Dá comida a alguém", "Toma um remédio", "Dá um remédio a alguém"],
    "ru": ["Вдыхает газ", "В комнату проникла опасность", "Ломает щиток", "Находит тайный ход", "Находит записку", "Находит щиток", "Не может нести больше предметов", "Не может нести больше оружия", "Подбирает еду", "Подбирает лекарство", "Подбирает оружие", "Наедине с кем-то (оба под подозрением)", "Наедине с убийцей", "Наедине с жертвой", "Начало партии", "Подвергается нападению", "Подвергается нападению в последний день", "Его лечит другой", "Чинит щиток", "Действует при смерти", "Действует голодным", "Действует раненым", "Входит в тёмную комнату", "Использует тайный ход", "Даёт кому-то еду", "Принимает лекарство", "Даёт кому-то лекарство"],
    "ja": ["ガスを吸う", "部屋に危険が侵入した", "配電盤を壊す", "隠し通路を見つける", "メモを見つける", "配電盤を見つける", "これ以上アイテムを持てない", "これ以上武器を持てない", "食料を拾う", "薬を拾う", "武器を拾う", "誰かと二人きり（どちらも怪しい）", "キラーと二人きり", "ターゲットと二人きり", "対戦開始", "襲われる", "最終日に襲われる", "他の人に治療される", "配電盤を直す", "瀕死の状態で行動する", "空腹の状態で行動する", "負傷した状態で行動する", "暗い部屋に入る", "隠し通路を使う", "誰かに食料をあげる", "自分に薬を使う", "誰かに薬をあげる"],
    "ko": ["가스를 들이마심", "방에 위험이 침입함", "배전반을 부숨", "비밀 통로를 발견함", "메모를 발견함", "배전반을 발견함", "아이템을 더 들 수 없음", "무기를 더 들 수 없음", "음식을 주움", "약을 주움", "무기를 주움", "누군가와 단둘이 (둘 다 수상함)", "킬러와 단둘이", "타깃과 단둘이", "게임 시작", "공격당함", "마지막 날에 공격당함", "다른 사람이 치료해 줌", "배전반을 고침", "빈사 상태로 행동함", "배고픈 상태로 행동함", "부상 상태로 행동함", "어두운 방에 들어감", "비밀 통로를 사용함", "누군가에게 음식을 줌", "스스로 약을 씀", "누군가에게 약을 줌"],
    "zh-CN": ["吸入毒气", "危险闯入了房间", "破坏配电箱", "发现密道", "发现纸条", "发现配电箱", "拿不下更多道具", "拿不下更多武器", "捡到食物", "捡到药品", "捡到武器", "与某人独处（两人都可疑）", "与杀手独处", "与目标独处", "对战开始", "遭到袭击", "最后一天遭到袭击", "被别人治疗", "修好配电箱", "濒死时行动", "饥饿时行动", "受伤时行动", "走进黑暗的房间", "使用密道", "把食物给别人", "自己用药", "把药给别人"],
    "zh-TW": ["吸入毒氣", "危險闖入了房間", "破壞配電箱", "發現密道", "發現紙條", "發現配電箱", "拿不下更多道具", "拿不下更多武器", "撿到食物", "撿到藥品", "撿到武器", "與某人獨處（兩人都可疑）", "與兇手獨處", "與目標獨處", "對戰開始", "遭到襲擊", "最後一天遭到襲擊", "被別人治療", "修好配電箱", "瀕死時行動", "飢餓時行動", "受傷時行動", "走進黑暗的房間", "使用密道", "把食物給別人", "自己用藥", "把藥給別人"],
}
for _l, _labels in _TALK_LABELS.items():
    for _k, _v in zip(("damagedByGasRoom", "dangerHasInvaded", "destroySwitchboard", "discoverBypass",
                       "discoverNote", "discoverSwitchboard", "fullItem", "fullWeapon", "getFood", "getMedicine", "getWeapon",
                       "killCheckKillerEachOther", "killCheckKillerOnlyOne", "killCheckTarget", "pawnGameStart", "raid",
                       "raidFinalDay", "recoveredByOtherUsingMedicine", "repairSwitchboard", "startAction_statusDying",
                       "startAction_statusHunger", "startAction_statusInjury", "stepIntoBlackoutRoom", "useBypass",
                       "useFoodForOther", "useMedicineForMyself", "useMedicineForOther"), _labels):
        S[_l]["talk_" + _k] = _v

_GAME_OPEN = {
    "en": "CRIMESIGHT is already open. Close it and press the button again: the launcher will open it for you, already connected.",
    "es": "CRIMESIGHT ya está abierto. Ciérralo y vuelve a pulsar el botón: el lanzador lo abre por ti, ya conectado.",
    "fr": "CRIMESIGHT est déjà ouvert. Fermez-le et appuyez de nouveau sur le bouton : le lanceur l'ouvre pour vous, déjà connecté.",
    "it": "CRIMESIGHT è già aperto. Chiudilo e premi di nuovo il pulsante: il launcher lo apre per te, già connesso.",
    "de": "CRIMESIGHT ist bereits geöffnet. Schließe es und drücke den Knopf erneut: Der Launcher öffnet es für dich, schon verbunden.",
    "pt": "O CRIMESIGHT já está aberto. Feche-o e aperte o botão de novo: o launcher abre para você, já conectado.",
    "ru": "CRIMESIGHT уже открыта. Закройте её и нажмите кнопку ещё раз: лаунчер сам откроет игру, уже с подключением.",
    "ja": "CRIMESIGHTはすでに起動しています。終了してからもう一度ボタンを押してください。ランチャーが接続済みの状態で起動します。",
    "ko": "CRIMESIGHT가 이미 실행 중입니다. 종료한 뒤 버튼을 다시 누르세요. 런처가 연결된 상태로 실행해 줍니다.",
    "zh-CN": "CRIMESIGHT 已经在运行。请先关闭它，再按一次按钮：启动器会帮你打开并自动连接。",
    "zh-TW": "CRIMESIGHT 已經在執行。請先關閉它，再按一次按鈕：啟動器會幫你開啟並自動連線。",
}
for _l, _v in _GAME_OPEN.items():
    S[_l]["err_game_open"] = _v

_LOCKED = {
    "en": "Windows won't let the launcher change the game's files ({path}). Make sure the game is closed. If you use “Controlled folder access” in Windows Security, allow the launcher there. You can also fix damaged files in Steam → CRIMESIGHT → Properties → Installed Files → “Verify integrity of game files”.",
    "es": "Windows no deja al lanzador modificar los archivos del juego ({path}). Comprueba que el juego está cerrado. Si usas el «Acceso controlado a carpetas» de Seguridad de Windows, permite ahí el lanzador. En Steam → CRIMESIGHT → Propiedades → Archivos instalados → «Verificar integridad» también se arreglan archivos dañados.",
    "fr": "Windows n'autorise pas le lanceur à modifier les fichiers du jeu ({path}). Vérifiez que le jeu est fermé. Si vous utilisez « Dispositif d'accès contrôlé aux dossiers » de Sécurité Windows, autorisez-y le lanceur. Steam → CRIMESIGHT → Propriétés → Fichiers installés → « Vérifier l'intégrité » répare aussi les fichiers endommagés.",
    "it": "Windows non permette al launcher di modificare i file del gioco ({path}). Assicurati che il gioco sia chiuso. Se usi «Accesso alle cartelle controllato» di Sicurezza di Windows, consenti lì il launcher. Steam → CRIMESIGHT → Proprietà → File installati → «Verifica integrità» ripara anche i file danneggiati.",
    "de": "Windows lässt den Launcher die Spieldateien nicht ändern ({path}). Prüfe, ob das Spiel geschlossen ist. Wenn du in der Windows-Sicherheit den „Überwachten Ordnerzugriff“ nutzt, erlaube dort den Launcher. Steam → CRIMESIGHT → Eigenschaften → Installierte Dateien → „Dateien auf Fehler überprüfen“ repariert beschädigte Dateien.",
    "pt": "O Windows não deixa o launcher modificar os arquivos do jogo ({path}). Verifique se o jogo está fechado. Se você usa o \"Acesso controlado a pastas\" da Segurança do Windows, permita o launcher lá. Steam → CRIMESIGHT → Propriedades → Arquivos instalados → \"Verificar integridade\" também corrige arquivos danificados.",
    "ru": "Windows не даёт лаунчеру изменить файлы игры ({path}). Убедитесь, что игра закрыта. Если включён «Контролируемый доступ к папкам» в Безопасности Windows, разрешите там лаунчер. Steam → CRIMESIGHT → Свойства → Установленные файлы → «Проверить целостность» также исправит повреждённые файлы.",
    "ja": "Windowsがランチャーによるゲームファイルの変更を許可していません（{path}）。ゲームが閉じているか確認してください。Windowsセキュリティの「コントロールされたフォルダーアクセス」を使っている場合は、ランチャーを許可してください。Steam → CRIMESIGHT → プロパティ → インストール済みファイル →「整合性を確認」で破損ファイルも直ります。",
    "ko": "Windows가 런처의 게임 파일 수정을 허용하지 않습니다({path}). 게임이 종료되어 있는지 확인하세요. Windows 보안의 '제어된 폴더 액세스'를 사용 중이라면 런처를 허용하세요. Steam → CRIMESIGHT → 속성 → 설치된 파일 → '무결성 확인'으로 손상된 파일도 복구됩니다.",
    "zh-CN": "Windows 不允许启动器修改游戏文件（{path}）。请确认游戏已关闭。如果你开启了 Windows 安全中心的“受控文件夹访问”，请在其中允许启动器。在 Steam → CRIMESIGHT → 属性 → 已安装文件 →“验证完整性”也能修复损坏的文件。",
    "zh-TW": "Windows 不允許啟動器修改遊戲檔案（{path}）。請確認遊戲已關閉。如果你開啟了 Windows 安全性的「受控制的資料夾存取」，請在其中允許啟動器。在 Steam → CRIMESIGHT → 內容 → 已安裝檔案 →「驗證完整性」也能修復損壞的檔案。",
}
for _l, _v in _LOCKED.items():
    S[_l]["err_game_locked"] = _v

# --- updating with the game, a session or another launcher open ------------------------------------
_UPD_CLOSE = {
    "en": dict(update_confirm_close="To update, the game, the current session and any other open launchers will be closed. If you're in a match, this counts as leaving it.",
               update_close_btn="Close everything and update", update_closing="Closing the game and the session to update…"),
    "es": dict(update_confirm_close="Para actualizar se cerrarán el juego, la sesión en marcha y cualquier otro lanzador abierto. Si estás en mitad de una partida, contará como abandono.",
               update_close_btn="Cerrar todo y actualizar", update_closing="Cerrando el juego y la sesión para actualizar…"),
    "fr": dict(update_confirm_close="Pour mettre à jour, le jeu, la session en cours et tout autre lanceur ouvert seront fermés. Si vous êtes en pleine partie, cela compte comme un abandon.",
               update_close_btn="Tout fermer et mettre à jour", update_closing="Fermeture du jeu et de la session pour la mise à jour…"),
    "it": dict(update_confirm_close="Per aggiornare verranno chiusi il gioco, la sessione in corso e qualsiasi altro launcher aperto. Se sei a metà partita, conta come abbandono.",
               update_close_btn="Chiudi tutto e aggiorna", update_closing="Chiusura del gioco e della sessione per l'aggiornamento…"),
    "de": dict(update_confirm_close="Zum Aktualisieren werden das Spiel, die laufende Sitzung und alle anderen offenen Launcher geschlossen. Mitten in einem Spiel zählt das als Verlassen.",
               update_close_btn="Alles schließen und aktualisieren", update_closing="Spiel und Sitzung werden für das Update geschlossen…"),
    "pt": dict(update_confirm_close="Para atualizar, o jogo, a sessão em andamento e qualquer outro launcher aberto serão fechados. Se você estiver no meio de uma partida, conta como abandono.",
               update_close_btn="Fechar tudo e atualizar", update_closing="Fechando o jogo e a sessão para atualizar…"),
    "ru": dict(update_confirm_close="Для обновления будут закрыты игра, текущий сеанс и другие открытые лаунчеры. Если вы посреди партии, это засчитается как выход.",
               update_close_btn="Закрыть всё и обновить", update_closing="Закрываю игру и сеанс для обновления…"),
    "ja": dict(update_confirm_close="アップデートのため、ゲーム・実行中のセッション・ほかに開いているランチャーを閉じます。対戦中の場合は途中退出になります。",
               update_close_btn="すべて閉じてアップデート", update_closing="アップデートのためゲームとセッションを終了しています…"),
    "ko": dict(update_confirm_close="업데이트하려면 게임, 진행 중인 세션, 열려 있는 다른 런처가 모두 종료됩니다. 대전 중이라면 이탈로 처리됩니다.",
               update_close_btn="모두 닫고 업데이트", update_closing="업데이트를 위해 게임과 세션을 종료하는 중…"),
    "zh-CN": dict(update_confirm_close="更新时会关闭游戏、正在进行的会话以及其他打开的启动器。如果你正在对战中，将算作中途退出。",
                  update_close_btn="全部关闭并更新", update_closing="正在关闭游戏和会话以进行更新…"),
    "zh-TW": dict(update_confirm_close="更新時會關閉遊戲、正在進行的工作階段以及其他開啟的啟動器。如果你正在對戰中，將算作中途退出。",
                  update_close_btn="全部關閉並更新", update_closing="正在關閉遊戲和工作階段以進行更新…"),
}
for _l, _d in _UPD_CLOSE.items():
    S[_l].update(_d)

_LINUX = {
    "en": "Linux / Steam Deck: also add this to CRIMESIGHT's launch options in Steam (Properties → General), or BepInEx won't load: {opt}",
    "es": "Linux / Steam Deck: añade también esto a las opciones de lanzamiento de CRIMESIGHT en Steam (Propiedades → General), o BepInEx no se cargará: {opt}",
    "fr": "Linux / Steam Deck : ajoutez aussi ceci aux options de lancement de CRIMESIGHT dans Steam (Propriétés → Général), sinon BepInEx ne se chargera pas : {opt}",
    "it": "Linux / Steam Deck: aggiungi anche questo alle opzioni di avvio di CRIMESIGHT su Steam (Proprietà → Generali), altrimenti BepInEx non si caricherà: {opt}",
    "de": "Linux / Steam Deck: Füge das auch zu den Startoptionen von CRIMESIGHT in Steam hinzu (Eigenschaften → Allgemein), sonst lädt BepInEx nicht: {opt}",
    "pt": "Linux / Steam Deck: adicione também isto às opções de inicialização do CRIMESIGHT na Steam (Propriedades → Geral), ou o BepInEx não carregará: {opt}",
    "ru": "Linux / Steam Deck: добавьте также это в параметры запуска CRIMESIGHT в Steam (Свойства → Общие), иначе BepInEx не загрузится: {opt}",
    "ja": "Linux / Steam Deck：SteamでCRIMESIGHTの起動オプション（プロパティ → 一般）にこれも追加してください。追加しないとBepInExが読み込まれません：{opt}",
    "ko": "Linux / Steam Deck: Steam에서 CRIMESIGHT 실행 옵션(속성 → 일반)에 이것도 추가하세요. 그렇지 않으면 BepInEx가 로드되지 않습니다: {opt}",
    "zh-CN": "Linux / Steam Deck：还需在 Steam 中 CRIMESIGHT 的启动选项（属性 → 通用）里加上这一行，否则 BepInEx 不会加载：{opt}",
    "zh-TW": "Linux / Steam Deck：還需在 Steam 中 CRIMESIGHT 的啟動選項（內容 → 一般）加上這一行，否則 BepInEx 不會載入：{opt}",
}
for _l, _v in _LINUX.items():
    S[_l]["bep_linux_note"] = _v

_lang = "en"



# stage creator (for now in English and Spanish; the other languages use English)
S["en"].update(
    stage_title='Scenario Creator',
    stage_reading='Reading the scenarios from your game… {pct}%',
    stage_base='Template',
    stage_name='Name',
    stage_name_ph='My scenario',
    stage_mine='My scenarios',
    stage_saved='Saved. To play it, turn on hot reload (BepInEx) in Mods.',
    stage_need_name='Give your scenario a name first.',
    stage_rotate='Rotate',
    stage_remove='Remove',
    stage_add='Add a room',
    stage_l_door='Door',
    stage_l_blocked='Blocked by furniture',
    stage_l_byway='Secret passage',
    stage_l_window='Window',
    stage_l_wolf='Wild dog entrance',
    stage_l_entrance='Front door',
    stage_l_gas='Gas leak',
    stage_l_spawn='Starting area',
    stage_ok='No problems.',
    stage_stats='{rooms} {rooms:room|rooms} · {doors} {doors:door|doors} · {wolves} {wolves:wild dog entrance|wild dog entrances} · {gas} {gas:gas leak|gas leaks} · {byways} {byways:secret passage|secret passages}',
    stage_p_no_rooms='Add at least one room.',
    stage_p_out_of_bounds='Room {room} is partly off the grid.',
    stage_p_overlap='Rooms {room} and {other} overlap.',
    stage_p_unreachable="Room {room} can't be reached from room 1: connect it with a door.",
    stage_p_entrance_blocked='The front door of room {room} is covered by another room.',
    stage_p_no_spawns='Choose at least one starting area.',
    stage_p_spawn_outside='A starting area is outside the rooms.',
    stage_p_spawn_blocked='A starting area is on top of furniture.',
    stage_p_gas_outside='A gas leak is outside the rooms.',
    stage_p_few_wolves="Wild dog entrances: {n}. The game's scenarios have {want}.",
    stage_p_few_gas="Gas leaks: {n}. The game's scenarios have at least {want}.",
    stage_p_few_byways="Secret passages: {n}. The game's scenarios have at least {want}.",
    stage_p_no_entrance='There is no entrance hall.',
    stage_saved_live="Saved. It now appears in the game's scenario list under its name.",
    stage_saved_errors="Saved, but it won't show up in the game until you fix the problems marked in red.",
    stage_room_need_bep="This room has custom scenarios. Without hot reload (BepInEx) you can't play them: the match can't start on one of them while you're in the room.",
    join_stages_entry='Custom scenarios',
    stage_room_failed="Couldn't prepare the custom scenarios ({err}). You can still play the normal ones.",
    stage_import_bad="That file isn't a CRIMESIGHT Revival scenario, or it's for another version of the game.",
    stage_imported="Scenario imported. It's already in your list.",
    stage_exported="Scenario saved to {path}. You can send that file to anyone.",
    stage_too_many='You can have {n} scenarios turned on at once. Turn one off first.',
    stage_saved_off="Saved, but turned off: you already have {n} scenarios turned on. Turn one off to use this one.",
    stage_import='Import',
    stage_export='Export',
    stage_none="You haven't saved any scenarios yet.",
)
S["es"].update(
    stage_title='Creador de escenarios',
    stage_reading='Leyendo los escenarios de tu juego… {pct}%',
    stage_base='Plantilla',
    stage_name='Nombre',
    stage_name_ph='Mi escenario',
    stage_mine='Mis escenarios',
    stage_saved='Guardado. Para jugarlo, activa la recarga en caliente (BepInEx) en Mods.',
    stage_need_name='Primero ponle un nombre a tu escenario.',
    stage_rotate='Girar',
    stage_remove='Quitar',
    stage_add='Añadir una habitación',
    stage_l_door='Puerta',
    stage_l_blocked='Tapado con muebles',
    stage_l_byway='Pasadizo',
    stage_l_window='Ventana',
    stage_l_wolf='Entrada de perros salvajes',
    stage_l_entrance='Puerta principal',
    stage_l_gas='Escape de gas',
    stage_l_spawn='Área de salida',
    stage_ok='Sin problemas.',
    stage_stats='{rooms} {rooms:habitación|habitaciones} · {doors} {doors:puerta|puertas} · {wolves} {wolves:entrada de perros salvajes|entradas de perros salvajes} · {gas} {gas:escape de gas|escapes de gas} · {byways} {byways:pasadizo|pasadizos}',
    stage_p_no_rooms='Añade al menos una habitación.',
    stage_p_out_of_bounds='La habitación {room} se sale de la cuadrícula.',
    stage_p_overlap='Las habitaciones {room} y {other} se pisan.',
    stage_p_unreachable='No se puede llegar a la habitación {room} desde la 1: únela con una puerta.',
    stage_p_entrance_blocked='La puerta principal de la habitación {room} queda tapada por otra habitación.',
    stage_p_no_spawns='Elige al menos un área de salida.',
    stage_p_spawn_outside='Un área de salida está fuera de las habitaciones.',
    stage_p_spawn_blocked='Un área de salida cae encima de un mueble.',
    stage_p_gas_outside='Un escape de gas está fuera de las habitaciones.',
    stage_p_few_wolves='Entradas de perros salvajes: {n}. Los escenarios del juego tienen {want}.',
    stage_p_few_gas='Escapes de gas: {n}. Los escenarios del juego tienen al menos {want}.',
    stage_p_few_byways='Pasadizos: {n}. Los escenarios del juego tienen al menos {want}.',
    stage_p_no_entrance='No hay recibidor (habitación de entrada).',
    stage_saved_live='Guardado. Ya sale en la lista de escenarios del juego, con su nombre.',
    stage_saved_errors='Guardado, pero no saldrá en el juego hasta que arregles los problemas marcados en rojo.',
    stage_room_need_bep='Esta sala tiene escenarios personalizados. Sin la recarga en caliente (BepInEx) no puedes jugarlos: la partida no podrá empezar con uno de ellos mientras estés en la sala.',
    join_stages_entry='Escenarios personalizados',
    stage_room_failed='No he podido preparar los escenarios personalizados ({err}). Puedes jugar los normales.',
    stage_import_bad='Ese archivo no es un escenario de CRIMESIGHT Revival, o es de otra versión del juego.',
    stage_imported='Escenario importado. Ya está en tu lista.',
    stage_exported='Escenario guardado en {path}. Pásale ese archivo a quien quieras.',
    stage_too_many='Puedes tener {n} escenarios activados a la vez. Desactiva antes alguno.',
    stage_saved_off='Guardado, pero desactivado: ya tienes {n} escenarios activos. Desactiva alguno para usar este.',
    stage_import='Importar',
    stage_export='Exportar',
    stage_none='Aún no has guardado ningún escenario.',
)
S["fr"].update(
    stage_title='Créateur de scénarios',
    stage_reading='Lecture des scénarios de votre jeu… {pct}%',
    stage_base='Modèle',
    stage_name='Nom',
    stage_name_ph='Mon scénario',
    stage_mine='Mes scénarios',
    stage_saved='Enregistré. Pour y jouer, activez le rechargement à chaud (BepInEx) dans Mods.',
    stage_need_name="Donnez d'abord un nom à votre scénario.",
    stage_rotate='Tourner',
    stage_remove='Retirer',
    stage_add='Ajouter une pièce',
    stage_l_door='Porte',
    stage_l_blocked='Bloquée par des meubles',
    stage_l_byway='Passage secret',
    stage_l_window='Fenêtre',
    stage_l_wolf='Entrée des chiens sauvages',
    stage_l_entrance="Porte d'entrée",
    stage_l_gas='Fuite de gaz',
    stage_l_spawn='Zone de départ',
    stage_ok='Aucun problème.',
    stage_stats='{rooms} {rooms:pièce|pièces} · {doors} {doors:porte|portes} · {wolves} {wolves:entrée de chiens sauvages|entrées de chiens sauvages} · {gas} {gas:fuite de gaz|fuites de gaz} · {byways} {byways:passage secret|passages secrets}',
    stage_p_no_rooms='Ajoutez au moins une pièce.',
    stage_p_out_of_bounds='La pièce {room} dépasse de la grille.',
    stage_p_overlap='Les pièces {room} et {other} se chevauchent.',
    stage_p_unreachable='La pièce {room} est inaccessible depuis la pièce 1 : reliez-la par une porte.',
    stage_p_entrance_blocked="La porte d'entrée de la pièce {room} est couverte par une autre pièce.",
    stage_p_no_spawns='Choisissez au moins une zone de départ.',
    stage_p_spawn_outside='Une zone de départ est hors des pièces.',
    stage_p_spawn_blocked='Une zone de départ est sur un meuble.',
    stage_p_gas_outside='Une fuite de gaz est hors des pièces.',
    stage_p_few_wolves='Entrées de chiens sauvages : {n}. Les scénarios du jeu en ont {want}.',
    stage_p_few_gas='Fuites de gaz : {n}. Les scénarios du jeu en ont au moins {want}.',
    stage_p_few_byways='Passages secrets : {n}. Les scénarios du jeu en ont au moins {want}.',
    stage_p_no_entrance="Il n'y a pas de hall d'entrée.",
    stage_saved_live='Enregistré. Il est maintenant dans la liste des scénarios du jeu, avec son nom.',
    stage_saved_errors="Enregistré, mais il n'apparaîtra pas en jeu tant que les problèmes signalés en rouge ne sont pas corrigés.",
    stage_room_need_bep="Ce salon a des scénarios personnalisés. Sans le rechargement à chaud (BepInEx), vous ne pouvez pas y jouer : la partie ne pourra pas commencer sur l'un d'eux tant que vous êtes dans le salon.",
    join_stages_entry='Scénarios personnalisés',
    stage_room_failed='Impossible de préparer les scénarios personnalisés ({err}). Vous pouvez jouer aux scénarios normaux.',
    stage_import_bad="Ce fichier n'est pas un scénario CRIMESIGHT Revival, ou il est pour une autre version du jeu.",
    stage_imported='Scénario importé. Il est déjà dans votre liste.',
    stage_exported='Scénario enregistré dans {path}. Envoyez ce fichier à qui vous voulez.',
    stage_too_many="Vous pouvez avoir {n} scénarios activés à la fois. Désactivez-en un d'abord.",
    stage_saved_off='Enregistré, mais désactivé : vous avez déjà {n} scénarios activés. Désactivez-en un pour utiliser celui-ci.',
    stage_import='Importer',
    stage_export='Exporter',
    stage_none="Vous n'avez encore enregistré aucun scénario.",
)
S["it"].update(
    stage_title='Creatore di scenari',
    stage_reading='Lettura degli scenari dal tuo gioco… {pct}%',
    stage_base='Modello',
    stage_name='Nome',
    stage_name_ph='Il mio scenario',
    stage_mine='I miei scenari',
    stage_saved='Salvato. Per giocarci, attiva la ricarica a caldo (BepInEx) in Mod.',
    stage_need_name='Dai prima un nome al tuo scenario.',
    stage_rotate='Ruota',
    stage_remove='Rimuovi',
    stage_add='Aggiungi una stanza',
    stage_l_door='Porta',
    stage_l_blocked='Bloccata dai mobili',
    stage_l_byway='Passaggio segreto',
    stage_l_window='Finestra',
    stage_l_wolf='Ingresso dei cani selvatici',
    stage_l_entrance="Porta d'ingresso",
    stage_l_gas='Fuga di gas',
    stage_l_spawn='Area iniziale',
    stage_ok='Nessun problema.',
    stage_stats='{rooms} {rooms:stanza|stanze} · {doors} {doors:porta|porte} · {wolves} {wolves:ingresso dei cani selvatici|ingressi dei cani selvatici} · {gas} {gas:fuga di gas|fughe di gas} · {byways} {byways:passaggio segreto|passaggi segreti}',
    stage_p_no_rooms='Aggiungi almeno una stanza.',
    stage_p_out_of_bounds='La stanza {room} esce in parte dalla griglia.',
    stage_p_overlap='Le stanze {room} e {other} si sovrappongono.',
    stage_p_unreachable='La stanza {room} non è raggiungibile dalla stanza 1: collegala con una porta.',
    stage_p_entrance_blocked="La porta d'ingresso della stanza {room} è coperta da un'altra stanza.",
    stage_p_no_spawns="Scegli almeno un'area iniziale.",
    stage_p_spawn_outside="Un'area iniziale è fuori dalle stanze.",
    stage_p_spawn_blocked="Un'area iniziale è sopra un mobile.",
    stage_p_gas_outside='Una fuga di gas è fuori dalle stanze.',
    stage_p_few_wolves='Ingressi dei cani selvatici: {n}. Gli scenari del gioco ne hanno {want}.',
    stage_p_few_gas='Fughe di gas: {n}. Gli scenari del gioco ne hanno almeno {want}.',
    stage_p_few_byways='Passaggi segreti: {n}. Gli scenari del gioco ne hanno almeno {want}.',
    stage_p_no_entrance="Manca l'atrio d'ingresso.",
    stage_saved_live="Salvato. Ora è nell'elenco degli scenari del gioco, con il suo nome.",
    stage_saved_errors='Salvato, ma non comparirà nel gioco finché non correggi i problemi segnati in rosso.',
    stage_room_need_bep='Questa stanza ha scenari personalizzati. Senza la ricarica a caldo (BepInEx) non puoi giocarci: la partita non potrà iniziare su uno di essi finché sei nella stanza.',
    join_stages_entry='Scenari personalizzati',
    stage_room_failed='Impossibile preparare gli scenari personalizzati ({err}). Puoi giocare a quelli normali.',
    stage_import_bad="Quel file non è uno scenario di CRIMESIGHT Revival, oppure è per un'altra versione del gioco.",
    stage_imported='Scenario importato. È già nel tuo elenco.',
    stage_exported='Scenario salvato in {path}. Manda quel file a chi vuoi.',
    stage_too_many='Puoi avere {n} scenari attivi alla volta. Disattivane prima uno.',
    stage_saved_off='Salvato, ma disattivato: hai già {n} scenari attivi. Disattivane uno per usare questo.',
    stage_import='Importa',
    stage_export='Esporta',
    stage_none='Non hai ancora salvato nessuno scenario.',
)
S["de"].update(
    stage_title='Szenario-Editor',
    stage_reading='Szenarien aus deinem Spiel werden gelesen… {pct}%',
    stage_base='Vorlage',
    stage_name='Name',
    stage_name_ph='Mein Szenario',
    stage_mine='Meine Szenarien',
    stage_saved='Gespeichert. Zum Spielen aktiviere Hot Reload (BepInEx) unter Mods.',
    stage_need_name='Gib deinem Szenario zuerst einen Namen.',
    stage_rotate='Drehen',
    stage_remove='Entfernen',
    stage_add='Raum hinzufügen',
    stage_l_door='Tür',
    stage_l_blocked='Von Möbeln versperrt',
    stage_l_byway='Geheimgang',
    stage_l_window='Fenster',
    stage_l_wolf='Eingang für wilde Hunde',
    stage_l_entrance='Haustür',
    stage_l_gas='Gasleck',
    stage_l_spawn='Startbereich',
    stage_ok='Keine Probleme.',
    stage_stats='{rooms} {rooms:Raum|Räume} · {doors} {doors:Tür|Türen} · {wolves} {wolves:Eingang für wilde Hunde|Eingänge für wilde Hunde} · {gas} {gas:Gasleck|Gaslecks} · {byways} {byways:Geheimgang|Geheimgänge}',
    stage_p_no_rooms='Füge mindestens einen Raum hinzu.',
    stage_p_out_of_bounds='Raum {room} ragt über das Raster hinaus.',
    stage_p_overlap='Die Räume {room} und {other} überlappen sich.',
    stage_p_unreachable='Raum {room} ist von Raum 1 aus nicht erreichbar: Verbinde ihn mit einer Tür.',
    stage_p_entrance_blocked='Die Haustür von Raum {room} wird von einem anderen Raum verdeckt.',
    stage_p_no_spawns='Wähle mindestens einen Startbereich.',
    stage_p_spawn_outside='Ein Startbereich liegt außerhalb der Räume.',
    stage_p_spawn_blocked='Ein Startbereich liegt auf einem Möbelstück.',
    stage_p_gas_outside='Ein Gasleck liegt außerhalb der Räume.',
    stage_p_few_wolves='Eingänge für wilde Hunde: {n}. Die Szenarien des Spiels haben {want}.',
    stage_p_few_gas='Gaslecks: {n}. Die Szenarien des Spiels haben mindestens {want}.',
    stage_p_few_byways='Geheimgänge: {n}. Die Szenarien des Spiels haben mindestens {want}.',
    stage_p_no_entrance='Es gibt keine Eingangshalle.',
    stage_saved_live='Gespeichert. Es steht jetzt mit seinem Namen in der Szenarioliste des Spiels.',
    stage_saved_errors='Gespeichert, erscheint aber erst im Spiel, wenn die rot markierten Probleme behoben sind.',
    stage_room_need_bep='Dieser Raum hat eigene Szenarien. Ohne Hot Reload (BepInEx) kannst du sie nicht spielen: Solange du im Raum bist, kann keine Partie auf einem davon starten.',
    join_stages_entry='Eigene Szenarien',
    stage_room_failed='Die eigenen Szenarien konnten nicht vorbereitet werden ({err}). Die normalen kannst du spielen.',
    stage_import_bad='Diese Datei ist kein CRIMESIGHT-Revival-Szenario oder gehört zu einer anderen Spielversion.',
    stage_imported='Szenario importiert. Es steht schon in deiner Liste.',
    stage_exported='Szenario gespeichert unter {path}. Schick die Datei, wem du willst.',
    stage_too_many='Du kannst {n} Szenarien gleichzeitig eingeschaltet haben. Schalte zuerst eines aus.',
    stage_saved_off='Gespeichert, aber ausgeschaltet: Du hast schon {n} Szenarien an. Schalte eines aus, um dieses zu nutzen.',
    stage_import='Importieren',
    stage_export='Exportieren',
    stage_none='Du hast noch kein Szenario gespeichert.',
)
S["pt"].update(
    stage_title='Criador de cenários',
    stage_reading='Lendo os cenários do seu jogo… {pct}%',
    stage_base='Modelo',
    stage_name='Nome',
    stage_name_ph='Meu cenário',
    stage_mine='Meus cenários',
    stage_saved='Salvo. Para jogá-lo, ative a recarga instantânea (BepInEx) em Mods.',
    stage_need_name='Dê primeiro um nome ao seu cenário.',
    stage_rotate='Girar',
    stage_remove='Remover',
    stage_add='Adicionar uma sala',
    stage_l_door='Porta',
    stage_l_blocked='Bloqueada por móveis',
    stage_l_byway='Passagem secreta',
    stage_l_window='Janela',
    stage_l_wolf='Entrada dos cães selvagens',
    stage_l_entrance='Porta da frente',
    stage_l_gas='Vazamento de gás',
    stage_l_spawn='Área inicial',
    stage_ok='Nenhum problema.',
    stage_stats='{rooms} {rooms:sala|salas} · {doors} {doors:porta|portas} · {wolves} {wolves:entrada de cães selvagens|entradas de cães selvagens} · {gas} {gas:vazamento de gás|vazamentos de gás} · {byways} {byways:passagem secreta|passagens secretas}',
    stage_p_no_rooms='Adicione pelo menos uma sala.',
    stage_p_out_of_bounds='A sala {room} está parcialmente fora da grade.',
    stage_p_overlap='As salas {room} e {other} se sobrepõem.',
    stage_p_unreachable='Não dá para chegar à sala {room} a partir da sala 1: conecte-a com uma porta.',
    stage_p_entrance_blocked='A porta da frente da sala {room} está coberta por outra sala.',
    stage_p_no_spawns='Escolha pelo menos uma área inicial.',
    stage_p_spawn_outside='Uma área inicial está fora das salas.',
    stage_p_spawn_blocked='Uma área inicial está em cima de um móvel.',
    stage_p_gas_outside='Um vazamento de gás está fora das salas.',
    stage_p_few_wolves='Entradas de cães selvagens: {n}. Os cenários do jogo têm {want}.',
    stage_p_few_gas='Vazamentos de gás: {n}. Os cenários do jogo têm pelo menos {want}.',
    stage_p_few_byways='Passagens secretas: {n}. Os cenários do jogo têm pelo menos {want}.',
    stage_p_no_entrance='Não há hall de entrada.',
    stage_saved_live='Salvo. Agora está na lista de cenários do jogo, com o nome dele.',
    stage_saved_errors='Salvo, mas só vai aparecer no jogo quando você corrigir os problemas marcados em vermelho.',
    stage_room_need_bep='Esta sala tem cenários personalizados. Sem a recarga instantânea (BepInEx) você não pode jogá-los: a partida não vai poder começar com um deles enquanto você estiver na sala.',
    join_stages_entry='Cenários personalizados',
    stage_room_failed='Não foi possível preparar os cenários personalizados ({err}). Você pode jogar os normais.',
    stage_import_bad='Esse arquivo não é um cenário do CRIMESIGHT Revival, ou é de outra versão do jogo.',
    stage_imported='Cenário importado. Já está na sua lista.',
    stage_exported='Cenário salvo em {path}. Mande esse arquivo para quem quiser.',
    stage_too_many='Você pode ter {n} cenários ativados ao mesmo tempo. Desative algum antes.',
    stage_saved_off='Salvo, mas desativado: você já tem {n} cenários ativos. Desative algum para usar este.',
    stage_import='Importar',
    stage_export='Exportar',
    stage_none='Você ainda não salvou nenhum cenário.',
)
S["ru"].update(
    stage_title='Редактор сценариев',
    stage_reading='Чтение сценариев из вашей игры… {pct}%',
    stage_base='Шаблон',
    stage_name='Название',
    stage_name_ph='Мой сценарий',
    stage_mine='Мои сценарии',
    stage_saved='Сохранено. Чтобы сыграть, включите горячую перезагрузку (BepInEx) в разделе «Моды».',
    stage_need_name='Сначала дайте сценарию название.',
    stage_rotate='Повернуть',
    stage_remove='Убрать',
    stage_add='Добавить комнату',
    stage_l_door='Дверь',
    stage_l_blocked='Заставлена мебелью',
    stage_l_byway='Тайный ход',
    stage_l_window='Окно',
    stage_l_wolf='Вход для диких собак',
    stage_l_entrance='Входная дверь',
    stage_l_gas='Утечка газа',
    stage_l_spawn='Стартовая область',
    stage_ok='Проблем нет.',
    stage_stats='Комнат: {rooms} · дверей: {doors} · входов для диких собак: {wolves} · утечек газа: {gas} · тайных ходов: {byways}',
    stage_p_no_rooms='Добавьте хотя бы одну комнату.',
    stage_p_out_of_bounds='Комната {room} частично выходит за сетку.',
    stage_p_overlap='Комнаты {room} и {other} пересекаются.',
    stage_p_unreachable='В комнату {room} нельзя попасть из комнаты 1: соедините её дверью.',
    stage_p_entrance_blocked='Входная дверь комнаты {room} закрыта другой комнатой.',
    stage_p_no_spawns='Выберите хотя бы одну стартовую область.',
    stage_p_spawn_outside='Стартовая область находится вне комнат.',
    stage_p_spawn_blocked='Стартовая область стоит на мебели.',
    stage_p_gas_outside='Утечка газа находится вне комнат.',
    stage_p_few_wolves='Входов для диких собак: {n}. В сценариях игры их {want}.',
    stage_p_few_gas='Утечек газа: {n}. В сценариях игры их не меньше {want}.',
    stage_p_few_byways='Тайных ходов: {n}. В сценариях игры их не меньше {want}.',
    stage_p_no_entrance='Нет прихожей.',
    stage_saved_live='Сохранено. Сценарий уже в списке сценариев игры под своим названием.',
    stage_saved_errors='Сохранено, но в игре он не появится, пока не исправлены проблемы, отмеченные красным.',
    stage_room_need_bep='В этой комнате есть свои сценарии. Без горячей перезагрузки (BepInEx) вы не сможете в них играть: пока вы в комнате, партию нельзя начать ни на одном из них.',
    join_stages_entry='Свои сценарии',
    stage_room_failed='Не удалось подготовить свои сценарии ({err}). Обычные сценарии доступны.',
    stage_import_bad='Этот файл не является сценарием CRIMESIGHT Revival или предназначен для другой версии игры.',
    stage_imported='Сценарий импортирован. Он уже в вашем списке.',
    stage_exported='Сценарий сохранён в {path}. Отправьте этот файл кому хотите.',
    stage_too_many='Одновременно можно включить {n} сценариев. Сначала отключите один.',
    stage_saved_off='Сохранено, но отключено: у вас уже включено сценариев: {n}. Отключите один, чтобы использовать этот.',
    stage_import='Импорт',
    stage_export='Экспорт',
    stage_none='Вы ещё не сохранили ни одного сценария.',
)
S["ja"].update(
    stage_title='ステージクリエイター',
    stage_reading='ゲームからステージを読み込み中… {pct}%',
    stage_base='テンプレート',
    stage_name='名前',
    stage_name_ph='マイステージ',
    stage_mine='マイステージ一覧',
    stage_saved='保存しました。遊ぶには「MOD」でホットリロード（BepInEx）をオンにしてください。',
    stage_need_name='先にステージに名前を付けてください。',
    stage_rotate='回転',
    stage_remove='削除',
    stage_add='部屋を追加',
    stage_l_door='ドア',
    stage_l_blocked='家具でふさがれている',
    stage_l_byway='隠し通路',
    stage_l_window='窓',
    stage_l_wolf='野犬の侵入口',
    stage_l_entrance='玄関',
    stage_l_gas='ガス漏れ',
    stage_l_spawn='スタートエリア',
    stage_ok='問題ありません。',
    stage_stats='部屋 {rooms} · ドア {doors} · 野犬の侵入口 {wolves} · ガス漏れ {gas} · 隠し通路 {byways}',
    stage_p_no_rooms='部屋を1つ以上追加してください。',
    stage_p_out_of_bounds='部屋{room}がグリッドからはみ出しています。',
    stage_p_overlap='部屋{room}と部屋{other}が重なっています。',
    stage_p_unreachable='部屋{room}に部屋1から行けません。ドアでつないでください。',
    stage_p_entrance_blocked='部屋{room}の玄関が別の部屋でふさがれています。',
    stage_p_no_spawns='スタートエリアを1つ以上選んでください。',
    stage_p_spawn_outside='スタートエリアが部屋の外にあります。',
    stage_p_spawn_blocked='スタートエリアが家具の上にあります。',
    stage_p_gas_outside='ガス漏れが部屋の外にあります。',
    stage_p_few_wolves='野犬の侵入口：{n}。ゲームのステージは{want}です。',
    stage_p_few_gas='ガス漏れ：{n}。ゲームのステージは{want}以上です。',
    stage_p_few_byways='隠し通路：{n}。ゲームのステージは{want}以上です。',
    stage_p_no_entrance='玄関ホールがありません。',
    stage_saved_live='保存しました。ゲームのステージ一覧にその名前で追加されました。',
    stage_saved_errors='保存しましたが、赤で示された問題を修正するまでゲームには表示されません。',
    stage_room_need_bep='このルームにはカスタムステージがあります。ホットリロード（BepInEx）がないと遊べません。あなたがルームにいる間は、カスタムステージで対戦を開始できません。',
    join_stages_entry='カスタムステージ',
    stage_room_failed='カスタムステージを準備できませんでした（{err}）。通常のステージは遊べます。',
    stage_import_bad='このファイルは CRIMESIGHT Revival のステージではないか、別のバージョンのゲーム用です。',
    stage_imported='ステージを読み込みました。一覧に追加されています。',
    stage_exported='ステージを {path} に保存しました。このファイルを好きな人に送ってください。',
    stage_too_many='同時にオンにできるステージは{n}個までです。先にどれかをオフにしてください。',
    stage_saved_off='保存しましたが、オフになっています。すでに{n}個のステージがオンです。使うにはどれかをオフにしてください。',
    stage_import='読み込む',
    stage_export='書き出す',
    stage_none='まだステージを保存していません。',
)
S["ko"].update(
    stage_title='스테이지 제작기',
    stage_reading='게임에서 스테이지를 읽는 중… {pct}%',
    stage_base='템플릿',
    stage_name='이름',
    stage_name_ph='내 스테이지',
    stage_mine='내 스테이지',
    stage_saved="저장했습니다. 플레이하려면 '모드'에서 실시간 반영(BepInEx)을 켜세요.",
    stage_need_name='먼저 스테이지에 이름을 지어 주세요.',
    stage_rotate='회전',
    stage_remove='제거',
    stage_add='방 추가',
    stage_l_door='문',
    stage_l_blocked='가구로 막힘',
    stage_l_byway='비밀 통로',
    stage_l_window='창문',
    stage_l_wolf='들개 입구',
    stage_l_entrance='현관문',
    stage_l_gas='가스 누출',
    stage_l_spawn='시작 칸',
    stage_ok='문제 없음.',
    stage_stats='방 {rooms} · 문 {doors} · 들개 입구 {wolves} · 가스 누출 {gas} · 비밀 통로 {byways}',
    stage_p_no_rooms='방을 하나 이상 추가하세요.',
    stage_p_out_of_bounds='방 {room}이(가) 격자 밖으로 나갔습니다.',
    stage_p_overlap='방 {room}과(와) 방 {other}이(가) 겹칩니다.',
    stage_p_unreachable='방 1에서 방 {room}(으)로 갈 수 없습니다. 문으로 연결하세요.',
    stage_p_entrance_blocked='방 {room}의 현관문이 다른 방에 가려져 있습니다.',
    stage_p_no_spawns='시작 칸을 하나 이상 고르세요.',
    stage_p_spawn_outside='시작 칸이 방 밖에 있습니다.',
    stage_p_spawn_blocked='시작 칸이 가구 위에 있습니다.',
    stage_p_gas_outside='가스 누출이 방 밖에 있습니다.',
    stage_p_few_wolves='들개 입구: {n}. 게임의 스테이지에는 {want}개가 있습니다.',
    stage_p_few_gas='가스 누출: {n}. 게임의 스테이지에는 최소 {want}개가 있습니다.',
    stage_p_few_byways='비밀 통로: {n}. 게임의 스테이지에는 최소 {want}개가 있습니다.',
    stage_p_no_entrance='현관 홀이 없습니다.',
    stage_saved_live='저장했습니다. 이제 게임의 스테이지 목록에 그 이름으로 나타납니다.',
    stage_saved_errors='저장했지만, 빨간색으로 표시된 문제를 고치기 전에는 게임에 나타나지 않습니다.',
    stage_room_need_bep='이 방에는 커스텀 스테이지가 있습니다. 실시간 반영(BepInEx)이 없으면 플레이할 수 없습니다. 당신이 방에 있는 동안에는 커스텀 스테이지로 게임을 시작할 수 없습니다.',
    join_stages_entry='커스텀 스테이지',
    stage_room_failed='커스텀 스테이지를 준비하지 못했습니다({err}). 일반 스테이지는 플레이할 수 있습니다.',
    stage_import_bad='이 파일은 CRIMESIGHT Revival 스테이지가 아니거나 다른 버전의 게임용입니다.',
    stage_imported='스테이지를 가져왔습니다. 이미 목록에 있습니다.',
    stage_exported='스테이지를 {path}에 저장했습니다. 원하는 사람에게 이 파일을 보내세요.',
    stage_too_many='스테이지는 한 번에 {n}개까지 켤 수 있습니다. 먼저 하나를 끄세요.',
    stage_saved_off='저장했지만 꺼져 있습니다. 이미 스테이지 {n}개가 켜져 있습니다. 이 스테이지를 쓰려면 하나를 끄세요.',
    stage_import='가져오기',
    stage_export='내보내기',
    stage_none='아직 저장한 스테이지가 없습니다.',
)
S["zh-CN"].update(
    stage_title='场景编辑器',
    stage_reading='正在读取你游戏中的场景… {pct}%',
    stage_base='模板',
    stage_name='名称',
    stage_name_ph='我的场景',
    stage_mine='我的场景',
    stage_saved='已保存。要游玩它，请在“模组”中开启热重载（BepInEx）。',
    stage_need_name='请先给你的场景起个名字。',
    stage_rotate='旋转',
    stage_remove='移除',
    stage_add='添加房间',
    stage_l_door='门',
    stage_l_blocked='被家具挡住',
    stage_l_byway='密道',
    stage_l_window='窗户',
    stage_l_wolf='野狗的入口',
    stage_l_entrance='正门',
    stage_l_gas='燃气泄漏',
    stage_l_spawn='起始区域',
    stage_ok='没有问题。',
    stage_stats='{rooms} 个房间 · {doors} 扇门 · {wolves} 个野狗入口 · {gas} 个燃气泄漏点 · {byways} 条密道',
    stage_p_no_rooms='请至少添加一个房间。',
    stage_p_out_of_bounds='房间 {room} 有一部分超出了网格。',
    stage_p_overlap='房间 {room} 和房间 {other} 重叠了。',
    stage_p_unreachable='从房间 1 无法到达房间 {room}：请用一扇门把它连起来。',
    stage_p_entrance_blocked='房间 {room} 的正门被另一个房间挡住了。',
    stage_p_no_spawns='请至少选择一个起始区域。',
    stage_p_spawn_outside='有一个起始区域在房间外。',
    stage_p_spawn_blocked='有一个起始区域在家具上。',
    stage_p_gas_outside='有一个燃气泄漏点在房间外。',
    stage_p_few_wolves='野狗的入口：{n}。游戏的场景有 {want} 个。',
    stage_p_few_gas='燃气泄漏点：{n}。游戏的场景至少有 {want} 个。',
    stage_p_few_byways='密道：{n}。游戏的场景至少有 {want} 条。',
    stage_p_no_entrance='没有门厅。',
    stage_saved_live='已保存。它现在以自己的名字出现在游戏的场景列表中。',
    stage_saved_errors='已保存，但在修复标红的问题之前，它不会出现在游戏中。',
    stage_room_need_bep='这个房间有自定义场景。没有热重载（BepInEx）就无法游玩：只要你在房间里，对战就无法用自定义场景开始。',
    join_stages_entry='自定义场景',
    stage_room_failed='无法准备自定义场景（{err}）。你仍可以玩普通场景。',
    stage_import_bad='该文件不是 CRIMESIGHT Revival 场景，或者属于其他版本的游戏。',
    stage_imported='场景已导入，已在你的列表中。',
    stage_exported='场景已保存到 {path}。把这个文件发给任何你想发的人。',
    stage_too_many='最多可同时启用 {n} 个场景。请先停用一个。',
    stage_saved_off='已保存，但处于停用状态：你已启用 {n} 个场景。停用其中一个才能使用这个。',
    stage_import='导入',
    stage_export='导出',
    stage_none='你还没有保存任何场景。',
)
S["zh-TW"].update(
    stage_title='場景編輯器',
    stage_reading='正在讀取你遊戲中的場景… {pct}%',
    stage_base='範本',
    stage_name='名稱',
    stage_name_ph='我的場景',
    stage_mine='我的場景',
    stage_saved='已儲存。要遊玩它，請在「模組」中開啟熱重載（BepInEx）。',
    stage_need_name='請先替你的場景取個名字。',
    stage_rotate='旋轉',
    stage_remove='移除',
    stage_add='新增房間',
    stage_l_door='門',
    stage_l_blocked='被家具擋住',
    stage_l_byway='密道',
    stage_l_window='窗戶',
    stage_l_wolf='野狗的入口',
    stage_l_entrance='正門',
    stage_l_gas='瓦斯外洩',
    stage_l_spawn='起始區塊',
    stage_ok='沒有問題。',
    stage_stats='{rooms} 個房間 · {doors} 扇門 · {wolves} 個野狗入口 · {gas} 個瓦斯外洩點 · {byways} 條密道',
    stage_p_no_rooms='請至少新增一個房間。',
    stage_p_out_of_bounds='房間 {room} 有一部分超出了格線。',
    stage_p_overlap='房間 {room} 和房間 {other} 重疊了。',
    stage_p_unreachable='從房間 1 無法到達房間 {room}：請用一扇門把它連起來。',
    stage_p_entrance_blocked='房間 {room} 的正門被另一個房間擋住了。',
    stage_p_no_spawns='請至少選擇一個起始區塊。',
    stage_p_spawn_outside='有一個起始區塊在房間外。',
    stage_p_spawn_blocked='有一個起始區塊在家具上。',
    stage_p_gas_outside='有一個瓦斯外洩點在房間外。',
    stage_p_few_wolves='野狗的入口：{n}。遊戲的場景有 {want} 個。',
    stage_p_few_gas='瓦斯外洩點：{n}。遊戲的場景至少有 {want} 個。',
    stage_p_few_byways='密道：{n}。遊戲的場景至少有 {want} 條。',
    stage_p_no_entrance='沒有門廳。',
    stage_saved_live='已儲存。它現在以自己的名字出現在遊戲的場景清單中。',
    stage_saved_errors='已儲存，但在修正標紅的問題之前，它不會出現在遊戲中。',
    stage_room_need_bep='這個房間有自訂場景。沒有熱重載（BepInEx）就無法遊玩：只要你在房間裡，對戰就無法用自訂場景開始。',
    join_stages_entry='自訂場景',
    stage_room_failed='無法準備自訂場景（{err}）。你仍可以玩一般場景。',
    stage_import_bad='該檔案不是 CRIMESIGHT Revival 場景，或者屬於其他版本的遊戲。',
    stage_imported='場景已匯入，已在你的清單中。',
    stage_exported='場景已儲存到 {path}。把這個檔案傳給任何你想傳的人。',
    stage_too_many='最多可同時啟用 {n} 個場景。請先停用一個。',
    stage_saved_off='已儲存，但處於停用狀態：你已啟用 {n} 個場景。停用其中一個才能使用這個。',
    stage_import='匯入',
    stage_export='匯出',
    stage_none='你還沒有儲存任何場景。',
)
# ---- launcher update: offered with its release notes
S["en"].update(update_title='New version available', update_ver='You have {cur}. The latest is {v}.', update_changes="What's new", update_no_notes='No notes for this version.', update_now='Update now', update_later='Not now', update_hint='To play with others, everyone needs the same version.', update_pill='Update available: {v}')
S["es"].update(update_title='Nueva versión disponible', update_ver='Tienes la {cur}. La última es la {v}.', update_changes='Novedades', update_no_notes='Esta versión no trae notas.', update_now='Actualizar ahora', update_later='Ahora no', update_hint='Para jugar con otras personas, todos necesitáis la misma versión.', update_pill='Actualización disponible: {v}')
S["fr"].update(update_title='Nouvelle version disponible', update_ver='Vous avez la {cur}. La dernière est la {v}.', update_changes='Nouveautés', update_no_notes='Pas de notes pour cette version.', update_now='Mettre à jour', update_later='Pas maintenant', update_hint="Pour jouer avec d'autres personnes, tout le monde doit avoir la même version.", update_pill='Mise à jour disponible : {v}')
S["it"].update(update_title='Nuova versione disponibile', update_ver="Hai la {cur}. L'ultima è la {v}.", update_changes='Novità', update_no_notes='Nessuna nota per questa versione.', update_now='Aggiorna ora', update_later='Non ora', update_hint='Per giocare con altre persone, tutti devono avere la stessa versione.', update_pill='Aggiornamento disponibile: {v}')
S["de"].update(update_title='Neue Version verfügbar', update_ver='Du hast {cur}. Die neueste ist {v}.', update_changes='Neuerungen', update_no_notes='Keine Hinweise zu dieser Version.', update_now='Jetzt aktualisieren', update_later='Nicht jetzt', update_hint='Zum Spielen mit anderen brauchen alle dieselbe Version.', update_pill='Update verfügbar: {v}')
S["pt"].update(update_title='Nova versão disponível', update_ver='Você tem a {cur}. A mais recente é a {v}.', update_changes='Novidades', update_no_notes='Sem notas para esta versão.', update_now='Atualizar agora', update_later='Agora não', update_hint='Para jogar com outras pessoas, todos precisam ter a mesma versão.', update_pill='Atualização disponível: {v}')
S["ru"].update(update_title='Доступна новая версия', update_ver='У вас {cur}. Последняя — {v}.', update_changes='Что нового', update_no_notes='Для этой версии нет заметок.', update_now='Обновить сейчас', update_later='Не сейчас', update_hint='Чтобы играть с другими, у всех должна быть одна и та же версия.', update_pill='Доступно обновление: {v}')
S["ja"].update(update_title='新しいバージョンがあります', update_ver='現在のバージョンは {cur}、最新は {v} です。', update_changes='更新内容', update_no_notes='このバージョンのメモはありません。', update_now='今すぐ更新', update_later='あとで', update_hint='他の人と遊ぶには、全員が同じバージョンである必要があります。', update_pill='更新があります：{v}')
S["ko"].update(update_title='새 버전이 있습니다', update_ver='현재 버전은 {cur}, 최신 버전은 {v}입니다.', update_changes='변경 사항', update_no_notes='이 버전에는 메모가 없습니다.', update_now='지금 업데이트', update_later='나중에', update_hint='다른 사람과 플레이하려면 모두 같은 버전이어야 합니다.', update_pill='업데이트 가능: {v}')
S["zh-CN"].update(update_title='有新版本可用', update_ver='你当前是 {cur}，最新版本是 {v}。', update_changes='更新内容', update_no_notes='此版本没有说明。', update_now='立即更新', update_later='暂不更新', update_hint='要和其他人一起玩，所有人都需要使用相同版本。', update_pill='有可用更新：{v}')
S["zh-TW"].update(update_title='有新版本可用', update_ver='你目前是 {cur}，最新版本是 {v}。', update_changes='更新內容', update_no_notes='此版本沒有說明。', update_now='立即更新', update_later='暫不更新', update_hint='要和其他人一起玩，所有人都需要使用相同版本。', update_pill='有可用更新：{v}')


# Stage creator: saving, undo, unsaved changes, stages that stopped working
S['en'].update(stage_name_taken='You already have a scenario called “{name}”. Pick another name.', stage_unsaved="Your changes to this scenario aren't saved. Throw them away?", stage_discard='Throw away', stage_keep='Keep editing', delete_q="Delete “{name}”? This can't be undone.", stage_undo='Undo', stage_redo='Redo', stage_broken="This scenario has problems now and won't show up in the game. Open it to see them.", stage_skipped="These scenarios of yours have problems and won't show up in the game: {names}. Open them in the Scenario Creator to fix them.")
S['es'].update(stage_name_taken='Ya tienes un escenario llamado «{name}». Elige otro nombre.', stage_unsaved='Los cambios de este escenario no están guardados. ¿Descartarlos?', stage_discard='Descartar', stage_keep='Seguir editando', delete_q="¿Eliminar «{name}»? No se puede deshacer.", stage_undo='Deshacer', stage_redo='Rehacer', stage_broken='Este escenario tiene problemas ahora y no aparecerá en el juego. Ábrelo para verlos.', stage_skipped='Estos escenarios tuyos tienen problemas y no aparecerán en el juego: {names}. Ábrelos en el Creador de escenarios para arreglarlos.')
S['fr'].update(stage_name_taken='Vous avez déjà un scénario nommé « {name} ». Choisissez un autre nom.', stage_unsaved='Les modifications de ce scénario ne sont pas enregistrées. Les abandonner ?', stage_discard='Abandonner', stage_keep='Continuer', delete_q="Supprimer « {name} » ? C'est définitif.", stage_undo='Annuler', stage_redo='Rétablir', stage_broken="Ce scénario a maintenant des problèmes et n'apparaîtra pas dans le jeu. Ouvrez-le pour les voir.", stage_skipped="Ces scénarios ont des problèmes et n'apparaîtront pas dans le jeu : {names}. Ouvrez-les dans le Créateur de scénarios pour les corriger.")
S['it'].update(stage_name_taken='Hai già uno scenario chiamato «{name}». Scegli un altro nome.', stage_unsaved='Le modifiche a questo scenario non sono salvate. Scartarle?', stage_discard='Scarta', stage_keep='Continua a modificare', delete_q='Eliminare «{name}»? Non si può annullare.', stage_undo='Annulla', stage_redo='Ripeti', stage_broken='Questo scenario ora ha dei problemi e non apparirà nel gioco. Aprilo per vederli.', stage_skipped='Questi tuoi scenari hanno dei problemi e non appariranno nel gioco: {names}. Aprili nel Creatore di scenari per sistemarli.')
S['de'].update(stage_name_taken='Du hast schon ein Szenario namens „{name}“. Wähle einen anderen Namen.', stage_unsaved='Deine Änderungen an diesem Szenario sind nicht gespeichert. Verwerfen?', stage_discard='Verwerfen', stage_keep='Weiter bearbeiten', delete_q='„{name}“ löschen? Das lässt sich nicht rückgängig machen.', stage_undo='Rückgängig', stage_redo='Wiederholen', stage_broken='Dieses Szenario hat jetzt Probleme und erscheint nicht im Spiel. Öffne es, um sie zu sehen.', stage_skipped='Diese Szenarien haben Probleme und erscheinen nicht im Spiel: {names}. Öffne sie im Szenario-Editor, um sie zu beheben.')
S['pt'].update(stage_name_taken='Você já tem um cenário chamado “{name}”. Escolha outro nome.', stage_unsaved='As alterações deste cenário não foram salvas. Descartá-las?', stage_discard='Descartar', stage_keep='Continuar editando', delete_q='Excluir “{name}”? Isso não pode ser desfeito.', stage_undo='Desfazer', stage_redo='Refazer', stage_broken='Este cenário agora tem problemas e não aparecerá no jogo. Abra-o para vê-los.', stage_skipped='Estes cenários seus têm problemas e não aparecerão no jogo: {names}. Abra-os no Criador de cenários para corrigi-los.')
S['ru'].update(stage_name_taken='У вас уже есть сценарий «{name}». Выберите другое название.', stage_unsaved='Изменения в этом сценарии не сохранены. Отменить их?', stage_discard='Отменить', stage_keep='Продолжить', delete_q='Удалить «{name}»? Это нельзя отменить.', stage_undo='Отменить', stage_redo='Повторить', stage_broken='В этом сценарии теперь есть проблемы, и он не появится в игре. Откройте его, чтобы их увидеть.', stage_skipped='В этих ваших сценариях есть проблемы, и они не появятся в игре: {names}. Откройте их в редакторе сценариев, чтобы исправить.')
S['ja'].update(stage_name_taken='「{name}」という名前のステージはすでにあります。別の名前にしてください。', stage_unsaved='このステージの変更は保存されていません。破棄しますか？', stage_discard='破棄', stage_keep='編集を続ける', delete_q='「{name}」を削除しますか？元に戻せません。', stage_undo='元に戻す', stage_redo='やり直す', stage_broken='このステージは現在問題があり、ゲームに表示されません。開いて確認してください。', stage_skipped='次のステージには問題があり、ゲームに表示されません：{names}。ステージクリエイターで開いて修正してください。')
S['ko'].update(stage_name_taken="'{name}' 이름의 스테이지가 이미 있습니다. 다른 이름을 고르세요.", stage_unsaved='이 스테이지의 변경 사항이 저장되지 않았습니다. 버릴까요?', stage_discard='버리기', stage_keep='계속 편집', delete_q="'{name}'을(를) 삭제할까요? 되돌릴 수 없습니다.", stage_undo='실행 취소', stage_redo='다시 실행', stage_broken='이 스테이지는 지금 문제가 있어 게임에 나오지 않습니다. 열어서 확인하세요.', stage_skipped='다음 스테이지에 문제가 있어 게임에 나오지 않습니다: {names}. 스테이지 제작기에서 열어 고치세요.')
S['zh-CN'].update(stage_name_taken='你已经有一个名为“{name}”的场景。请换个名字。', stage_unsaved='此场景的修改尚未保存。要放弃吗？', stage_discard='放弃', stage_keep='继续编辑', delete_q='删除“{name}”？此操作无法撤销。', stage_undo='撤销', stage_redo='重做', stage_broken='此场景现在有问题，不会出现在游戏中。打开它查看问题。', stage_skipped='你的这些场景有问题，不会出现在游戏中：{names}。请在场景编辑器中打开并修复。')
S['zh-TW'].update(stage_name_taken='你已經有一個名為「{name}」的場景。請換個名字。', stage_unsaved='此場景的修改尚未儲存。要放棄嗎？', stage_discard='放棄', stage_keep='繼續編輯', delete_q='刪除「{name}」？此操作無法復原。', stage_undo='復原', stage_redo='重做', stage_broken='此場景現在有問題，不會出現在遊戲中。開啟它查看問題。', stage_skipped='你的這些場景有問題，不會出現在遊戲中：{names}。請在場景編輯器中開啟並修正。')

# Stage creator: the rooms' names (the game shows none: from its file names and what each room looks like)
S['en'].update(stage_room_recp='Reception room', stage_room_hall='Hallway', stage_room_bill='Billiard room', stage_room_sunr='Sunroom', stage_room_test='Gallery', stage_room_ding='Dining room', stage_room_hast='Lounge', stage_room_prst='Drawing room', stage_room_tort='Workshop', stage_room_labo='Laboratory', stage_room_cort='Courtyard', stage_room_entr='Entrance hall')
S['es'].update(stage_room_recp='Sala de recepción', stage_room_hall='Pasillo', stage_room_bill='Sala de billar', stage_room_sunr='Solario', stage_room_test='Galería', stage_room_ding='Comedor', stage_room_hast='Salón', stage_room_prst='Sala de estar', stage_room_tort='Taller', stage_room_labo='Laboratorio', stage_room_cort='Patio', stage_room_entr='Vestíbulo')
S['fr'].update(stage_room_recp='Salon de réception', stage_room_hall='Couloir', stage_room_bill='Salle de billard', stage_room_sunr='Véranda', stage_room_test='Galerie', stage_room_ding='Salle à manger', stage_room_hast='Salon', stage_room_prst='Petit salon', stage_room_tort='Atelier', stage_room_labo='Laboratoire', stage_room_cort='Cour', stage_room_entr="Hall d'entrée")
S['it'].update(stage_room_recp='Sala di ricevimento', stage_room_hall='Corridoio', stage_room_bill='Sala da biliardo', stage_room_sunr='Veranda', stage_room_test='Galleria', stage_room_ding='Sala da pranzo', stage_room_hast='Salotto', stage_room_prst='Salottino', stage_room_tort='Officina', stage_room_labo='Laboratorio', stage_room_cort='Cortile', stage_room_entr='Atrio')
S['de'].update(stage_room_recp='Empfangszimmer', stage_room_hall='Flur', stage_room_bill='Billardzimmer', stage_room_sunr='Wintergarten', stage_room_test='Galerie', stage_room_ding='Speisezimmer', stage_room_hast='Salon', stage_room_prst='Wohnzimmer', stage_room_tort='Werkstatt', stage_room_labo='Labor', stage_room_cort='Innenhof', stage_room_entr='Eingangshalle')
S['pt'].update(stage_room_recp='Sala de recepção', stage_room_hall='Corredor', stage_room_bill='Sala de bilhar', stage_room_sunr='Solário', stage_room_test='Galeria', stage_room_ding='Sala de jantar', stage_room_hast='Salão', stage_room_prst='Sala de estar', stage_room_tort='Oficina', stage_room_labo='Laboratório', stage_room_cort='Pátio', stage_room_entr='Hall de entrada')
S['ru'].update(stage_room_recp='Приёмная', stage_room_hall='Коридор', stage_room_bill='Бильярдная', stage_room_sunr='Веранда', stage_room_test='Галерея', stage_room_ding='Столовая', stage_room_hast='Гостиная', stage_room_prst='Малая гостиная', stage_room_tort='Мастерская', stage_room_labo='Лаборатория', stage_room_cort='Внутренний двор', stage_room_entr='Вестибюль')
S['ja'].update(stage_room_recp='応接室', stage_room_hall='廊下', stage_room_bill='ビリヤード室', stage_room_sunr='サンルーム', stage_room_test='ギャラリー', stage_room_ding='ダイニング', stage_room_hast='ラウンジ', stage_room_prst='居間', stage_room_tort='作業場', stage_room_labo='研究室', stage_room_cort='中庭', stage_room_entr='玄関ホール')
S['ko'].update(stage_room_recp='응접실', stage_room_hall='복도', stage_room_bill='당구실', stage_room_sunr='선룸', stage_room_test='갤러리', stage_room_ding='식당', stage_room_hast='라운지', stage_room_prst='거실', stage_room_tort='작업실', stage_room_labo='연구실', stage_room_cort='안뜰', stage_room_entr='현관 홀')
S['zh-CN'].update(stage_room_recp='接待室', stage_room_hall='走廊', stage_room_bill='台球室', stage_room_sunr='阳光房', stage_room_test='画廊', stage_room_ding='餐厅', stage_room_hast='休息室', stage_room_prst='起居室', stage_room_tort='工作间', stage_room_labo='实验室', stage_room_cort='庭院', stage_room_entr='门厅')
S['zh-TW'].update(stage_room_recp='接待室', stage_room_hall='走廊', stage_room_bill='撞球室', stage_room_sunr='日光室', stage_room_test='畫廊', stage_room_ding='餐廳', stage_room_hast='休息室', stage_room_prst='起居室', stage_room_tort='工作間', stage_room_labo='實驗室', stage_room_cort='庭院', stage_room_entr='門廳')

# Stage creator: what left and right click do

# Only the same release plays together (core.same_release)
S['en'].update(err_release_update='This server runs version {theirs} and you have {mine}. Only the same version can play together: update the launcher to play here.', err_release_host='This server runs an older version than yours ({mine}). Only the same version can play together: the host needs to update.')
S['es'].update(err_release_update='Este servidor usa la versión {theirs} y tú tienes la {mine}. Solo se puede jugar juntos con la misma versión: actualiza el lanzador para jugar aquí.', err_release_host='Este servidor usa una versión más antigua que la tuya ({mine}). Solo se puede jugar juntos con la misma versión: el anfitrión tiene que actualizar.')
S['fr'].update(err_release_update='Ce serveur utilise la version {theirs} et vous avez la {mine}. Seule la même version peut jouer ensemble : mettez à jour le lanceur pour jouer ici.', err_release_host="Ce serveur utilise une version plus ancienne que la vôtre ({mine}). Seule la même version peut jouer ensemble : l'hôte doit mettre à jour.")
S['it'].update(err_release_update='Questo server usa la versione {theirs} e tu hai la {mine}. Si può giocare insieme solo con la stessa versione: aggiorna il launcher per giocare qui.', err_release_host="Questo server usa una versione più vecchia della tua ({mine}). Si può giocare insieme solo con la stessa versione: l'host deve aggiornare.")
S['de'].update(err_release_update='Dieser Server nutzt Version {theirs}, du hast {mine}. Zusammen spielen geht nur mit derselben Version: Aktualisiere den Launcher, um hier zu spielen.', err_release_host='Dieser Server nutzt eine ältere Version als deine ({mine}). Zusammen spielen geht nur mit derselben Version: Der Host muss aktualisieren.')
S['pt'].update(err_release_update='Este servidor usa a versão {theirs} e você tem a {mine}. Só a mesma versão pode jogar junto: atualize o launcher para jogar aqui.', err_release_host='Este servidor usa uma versão mais antiga que a sua ({mine}). Só a mesma versão pode jogar junto: o host precisa atualizar.')
S['ru'].update(err_release_update='На этом сервере версия {theirs}, а у вас {mine}. Играть вместе можно только на одной версии: обновите лаунчер, чтобы играть здесь.', err_release_host='На этом сервере версия старше вашей ({mine}). Играть вместе можно только на одной версии: организатору нужно обновиться.')
S['ja'].update(err_release_update='このサーバーのバージョンは {theirs}、あなたは {mine} です。同じバージョン同士でしか遊べません。ここで遊ぶにはランチャーを更新してください。', err_release_host='このサーバーはあなた（{mine}）より古いバージョンです。同じバージョン同士でしか遊べません。オーナーが更新する必要があります。')
S['ko'].update(err_release_update='이 서버는 {theirs} 버전이고 내 버전은 {mine}입니다. 같은 버전끼리만 함께 플레이할 수 있습니다: 여기서 플레이하려면 런처를 업데이트하세요.', err_release_host='이 서버는 내 버전({mine})보다 오래된 버전입니다. 같은 버전끼리만 함께 플레이할 수 있습니다: 방장이 업데이트해야 합니다.')
S['zh-CN'].update(err_release_update='此服务器的版本是 {theirs}，你的是 {mine}。只有相同版本才能一起玩：请更新启动器后再来。', err_release_host='此服务器的版本比你的（{mine}）旧。只有相同版本才能一起玩：需要房主更新。')
S['zh-TW'].update(err_release_update='此伺服器的版本是 {theirs}，你的是 {mine}。只有相同版本才能一起玩：請更新啟動器後再來。', err_release_host='此伺服器的版本比你的（{mine}）舊。只有相同版本才能一起玩：需要房主更新。')

def set_lang(lang):
    global _lang
    _lang = lang if lang in S else "en"


def get_lang():
    return _lang


# "{n} {n:avatar|avatars}": the word for 1 or for any other number (index.html's T does the same)
_BY_NUMBER = re.compile(r"\{(\w+):([^{}|]*)\|([^{}|]*)\}")


def t(key, **kw):
    text = S.get(_lang, {}).get(key) or S["en"].get(key) or key
    text = _BY_NUMBER.sub(lambda m: m[2 if str(kw.get(m[1])) == "1" else 3], text)
    try:
        return text.format(**kw)
    except (KeyError, IndexError, ValueError):
        return text


def table():
    """All the texts of the current language (with English fallback) for the interface."""
    out = dict(S["en"])
    out.update(S.get(_lang, {}))
    return out


def from_game_code(code):
    return GAME_CODES.get(str(code or "").upper())


def from_steam(name):
    return STEAM_CODES.get(str(name or "").lower())


# --- errors and notices that used to be in Spanish only (game start, scenarios, mods, setup) ---
_ERR_KEYS = ("err_exe_missing", "err_game_start", "art_missing", "stage_err_not_found", "stage_err_broken",
             "stage_err_base", "stage_err_layout", "err_game_file_missing", "err_game_version",
             "keys_err_read", "err_url_scheme", "close_running", "browser_open")
_ERRORS = {
    "en": ("Can't find CrimeSight.exe. Choose it with “Change game executable”.",
           "Couldn't start the game: {err}",
           "Some of the game's artwork wasn't found. The launcher works anyway.",
           "Can't find the scenarios in this copy of the game.",
           "One of the game's scenarios couldn't be read.",
           "Unknown base scenario.",
           "The layout has problems: fix the ones marked in red.",
           "Can't find {path}. Is that the CRIMESIGHT folder?",
           "The game's files aren't as expected. Is it a different version of the game?",
           "Couldn't read the keys from your copy of the game. Is it a different version of the game?",
           "The address must start with http:// or https://.",
           "A session is running. Close anyway?",
           "Open that address in your browser."),
    "es": ("No encuentro CrimeSight.exe. Elígelo con «Cambiar ejecutable del juego».",
           "No se pudo iniciar el juego: {err}",
           "No he encontrado algunas ilustraciones del juego. El lanzador funciona igual.",
           "No encuentro los escenarios en esta copia del juego.",
           "No se ha podido leer uno de los escenarios del juego.",
           "Escenario base desconocido.",
           "La distribución tiene problemas: corrige los marcados en rojo.",
           "No encuentro {path}. ¿Es la carpeta de CRIMESIGHT?",
           "Los archivos del juego no son como se esperaba. ¿Es otra versión del juego?",
           "No he podido leer las claves de tu copia del juego. ¿Es otra versión del juego?",
           "La dirección debe empezar por http:// o https://.",
           "Hay una sesión en marcha. ¿Cerrar de todas formas?",
           "Abre esa dirección en tu navegador."),
    "fr": ("Impossible de trouver CrimeSight.exe. Choisissez-le avec « Changer l'exécutable du jeu ».",
           "Impossible de lancer le jeu : {err}",
           "Certaines illustrations du jeu sont introuvables. Le lanceur fonctionne quand même.",
           "Impossible de trouver les scénarios dans cette copie du jeu.",
           "Un des scénarios du jeu n'a pas pu être lu.",
           "Scénario de base inconnu.",
           "La disposition a des problèmes : corrigez ceux marqués en rouge.",
           "Impossible de trouver {path}. Est-ce bien le dossier de CRIMESIGHT ?",
           "Les fichiers du jeu ne sont pas comme prévu. S'agit-il d'une autre version du jeu ?",
           "Impossible de lire les clés de votre copie du jeu. S'agit-il d'une autre version du jeu ?",
           "L'adresse doit commencer par http:// ou https://.",
           "Une session est en cours. Fermer quand même ?",
           "Ouvrez cette adresse dans votre navigateur."),
    "it": ("Non trovo CrimeSight.exe. Sceglilo con «Cambia eseguibile del gioco».",
           "Impossibile avviare il gioco: {err}",
           "Alcune illustrazioni del gioco non sono state trovate. Il launcher funziona comunque.",
           "Non trovo gli scenari in questa copia del gioco.",
           "Non è stato possibile leggere uno degli scenari del gioco.",
           "Scenario di base sconosciuto.",
           "La disposizione ha dei problemi: correggi quelli segnati in rosso.",
           "Non trovo {path}. È la cartella di CRIMESIGHT?",
           "I file del gioco non sono come previsto. È un'altra versione del gioco?",
           "Non è stato possibile leggere le chiavi dalla tua copia del gioco. È un'altra versione del gioco?",
           "L'indirizzo deve iniziare con http:// o https://.",
           "C'è una sessione in corso. Chiudere comunque?",
           "Apri quell'indirizzo nel browser."),
    "de": ("CrimeSight.exe nicht gefunden. Wähle sie mit „Spiel-EXE ändern“ aus.",
           "Das Spiel konnte nicht gestartet werden: {err}",
           "Einige Illustrationen des Spiels wurden nicht gefunden. Der Launcher funktioniert trotzdem.",
           "In dieser Kopie des Spiels wurden keine Szenarien gefunden.",
           "Eines der Szenarien des Spiels konnte nicht gelesen werden.",
           "Unbekanntes Basisszenario.",
           "Die Anordnung hat Probleme: Behebe die rot markierten.",
           "{path} nicht gefunden. Ist das der CRIMESIGHT-Ordner?",
           "Die Spieldateien sind nicht wie erwartet. Ist es eine andere Spielversion?",
           "Die Schlüssel konnten nicht aus deiner Kopie des Spiels gelesen werden. Ist es eine andere Spielversion?",
           "Die Adresse muss mit http:// oder https:// beginnen.",
           "Eine Sitzung läuft. Trotzdem schließen?",
           "Öffne diese Adresse in deinem Browser."),
    "pt": ("Não encontrei o CrimeSight.exe. Escolha-o em “Mudar executável do jogo”.",
           "Não foi possível iniciar o jogo: {err}",
           "Algumas ilustrações do jogo não foram encontradas. O launcher funciona mesmo assim.",
           "Não encontrei os cenários nesta cópia do jogo.",
           "Não foi possível ler um dos cenários do jogo.",
           "Cenário base desconhecido.",
           "O layout tem problemas: corrija os marcados em vermelho.",
           "Não encontrei {path}. É a pasta do CRIMESIGHT?",
           "Os arquivos do jogo não estão como esperado. É outra versão do jogo?",
           "Não foi possível ler as chaves da sua cópia do jogo. É outra versão do jogo?",
           "O endereço deve começar com http:// ou https://.",
           "Há uma sessão em andamento. Fechar mesmo assim?",
           "Abra esse endereço no seu navegador."),
    "ru": ("Не найден CrimeSight.exe. Выберите его кнопкой «Сменить exe-файл игры».",
           "Не удалось запустить игру: {err}",
           "Некоторые иллюстрации игры не найдены. Лаунчер всё равно работает.",
           "В этой копии игры не найдены сценарии.",
           "Не удалось прочитать один из сценариев игры.",
           "Неизвестный базовый сценарий.",
           "В планировке есть ошибки: исправьте отмеченные красным.",
           "Не найден {path}. Это папка CRIMESIGHT?",
           "Файлы игры не такие, как ожидалось. Может, это другая версия игры?",
           "Не удалось прочитать ключи из вашей копии игры. Может, это другая версия игры?",
           "Адрес должен начинаться с http:// или https://.",
           "Сеанс ещё идёт. Всё равно закрыть?",
           "Откройте этот адрес в браузере."),
    "ja": ("CrimeSight.exe が見つかりません。「ゲームの実行ファイルを変更」で選んでください。",
           "ゲームを起動できませんでした: {err}",
           "ゲームのイラストの一部が見つかりませんでした。ランチャーはそのまま使えます。",
           "このゲームのコピーにステージが見つかりません。",
           "ゲームのステージの1つを読み込めませんでした。",
           "不明なベースステージです。",
           "レイアウトに問題があります。赤く表示された箇所を直してください。",
           "{path} が見つかりません。CRIMESIGHT のフォルダーですか？",
           "ゲームファイルが想定と違います。別のバージョンのゲームではありませんか？",
           "ゲームのコピーからキーを読み込めませんでした。別のバージョンのゲームではありませんか？",
           "アドレスは http:// または https:// で始める必要があります。",
           "セッションが実行中です。それでも閉じますか？",
           "そのアドレスをブラウザで開いてください。"),
    "ko": ("CrimeSight.exe를 찾을 수 없습니다. '게임 실행 파일 변경'으로 선택하세요.",
           "게임을 시작할 수 없습니다: {err}",
           "게임 일러스트 일부를 찾지 못했습니다. 런처는 그대로 사용할 수 있습니다.",
           "이 게임 사본에서 스테이지를 찾을 수 없습니다.",
           "게임 스테이지 중 하나를 읽을 수 없습니다.",
           "알 수 없는 기본 스테이지입니다.",
           "배치에 문제가 있습니다. 빨간색으로 표시된 부분을 고치세요.",
           "{path}을(를) 찾을 수 없습니다. CRIMESIGHT 폴더가 맞나요?",
           "게임 파일이 예상과 다릅니다. 다른 버전의 게임인가요?",
           "게임 사본에서 키를 읽을 수 없습니다. 다른 버전의 게임인가요?",
           "주소는 http:// 또는 https://로 시작해야 합니다.",
           "세션이 실행 중입니다. 그래도 닫을까요?",
           "그 주소를 브라우저에서 여세요."),
    "zh-CN": ("找不到 CrimeSight.exe。请用“更改游戏可执行文件”选择它。",
              "无法启动游戏：{err}",
              "未找到游戏的部分插图。启动器仍可正常使用。",
              "在此游戏副本中找不到场景。",
              "无法读取游戏的某个场景。",
              "未知的基础场景。",
              "布局有问题：请修正标为红色的部分。",
              "找不到 {path}。这是 CRIMESIGHT 的文件夹吗？",
              "游戏文件与预期不符。是其他版本的游戏吗？",
              "无法从你的游戏副本中读取密钥。是其他版本的游戏吗？",
              "地址必须以 http:// 或 https:// 开头。",
              "有会话正在运行。仍要关闭吗？",
              "请在浏览器中打开该地址。"),
    "zh-TW": ("找不到 CrimeSight.exe。請用「變更遊戲執行檔」選擇它。",
              "無法啟動遊戲：{err}",
              "找不到遊戲的部分插圖。啟動器仍可正常使用。",
              "在此遊戲副本中找不到場景。",
              "無法讀取遊戲的某個場景。",
              "未知的基礎場景。",
              "版面配置有問題：請修正標為紅色的部分。",
              "找不到 {path}。這是 CRIMESIGHT 的資料夾嗎？",
              "遊戲檔案與預期不符。是其他版本的遊戲嗎？",
              "無法從你的遊戲副本讀取金鑰。是其他版本的遊戲嗎？",
              "地址必須以 http:// 或 https:// 開頭。",
              "有工作階段正在執行。仍要關閉嗎？",
              "請在瀏覽器中開啟該地址。"),
}
for _l, _v in _ERRORS.items():
    S[_l].update(zip(_ERR_KEYS, _v))

# --- server lines shown in the launcher's log -------------------------
_EVENTS = [
    (re.compile(r"match starts"), lambda m: t("ev_start")),
    (re.compile(r": (.+?) \([a-z]+\) WINS, \+(\d+)"), lambda m: t("ev_win", name=m.group(1), pts=m.group(2))),
    (re.compile(r": (.+?) \([a-z]+\) LOSES, \+(\d+)"), lambda m: t("ev_lose", name=m.group(1), pts=m.group(2))),
    (re.compile(r": (.+?) \([a-z]+\) DRAWS, \+(\d+)"), lambda m: t("ev_draw", name=m.group(1), pts=m.group(2))),
    (re.compile(r": (.+?) \([a-z]+\) QUITS"), lambda m: t("ev_quit", name=m.group(1))),
    (re.compile(r"the target has died"), lambda m: t("ev_kill")),
    (re.compile(r"last turn ends with no murder"), lambda m: t("ev_arrest")),
    (re.compile(r"a threat appears"), lambda m: t("ev_threat")),
    (re.compile(r"a gas leak appears"), lambda m: t("ev_gas")),
    (re.compile(r"Profile synced"), lambda m: t("ev_synced")),
]


def server_event(msg):
    """Translates a server log line, or None if it doesn't matter to the player."""
    for rx, fn in _EVENTS:
        m = rx.search(msg)
        if m:
            return fn(m)
    return None


# ------------------------------------------------------------------ READMEs of the mods folders
# README.txt of mods\, mods\models\ and mods\cursor\, written in the launcher's language (core.mods_dir,
# models_dir and cursor_dir). The three share one layout: title, what's in the folder, then short sections.
# "[Models]", "CSR_delete_this_mesh" and "[Cursor] the game uses cursor" are quoted exactly as they appear in the
# game's log and in Blender: change them here together with the plugin.
_READMES = {
    "en": ("""CRIMESIGHT Revival - mods
=========================

This is your mods folder. You manage everything in it from the launcher's Mods window.

  stamps\\      your stamp images
  avatars\\     your avatar images (to use as your profile picture)
  mod.json     optional: the name and author shown for your mods
  models\\      your 3D models and animations (see the README.txt inside)
  cursor\\      your custom cursor (see the README.txt inside)
  music\\       your songs
  stages\\      the scenarios you save in the Scenario Creator

Stamps and avatars
 - PNG, JPG, WEBP... Any size works: they're adjusted automatically.
 - They're added as new ones: the game's own stamps and avatars are never changed.
 - In a room, everyone sees the stamps and avatars of everyone in it.
 - A stamp shows no message in the match unless you give it one with the "Messages" button
   (Mods > Stamps & avatars). A number at the start of the file name (01_) only sets the order.
 - Changes appear right away. Stamps and avatars need Hot reload (BepInEx) on, in Mods > Settings.""",
           """CRIMESIGHT Revival - 3D models
==============================

Your own 3D models and animations. You manage them from the launcher, in Mods > Models.
They need Hot reload (BepInEx) on, in Mods > Settings.

  .fbx / .glb    your models; a subfolder with a model and its textures also works (handy for
                 downloads: unzip them here). The subfolder's name becomes the model's name.
  animations\\    your animations (see "Animations" below)
  images\\        portrait images for new characters (see "New characters" below)
  skeletons\\     one skeleton per character, for a perfect fit (see below)

Models
 - Give a model to a character in Mods > Models and it replaces that character's look.
 - In a room, everyone sees the models of everyone in it (if two players change the same
   character, the one who came in first counts).
   To see the originals instead of other players' models, turn off "Other players' models".
 - The game's animations play on your model.
 - Humanoid models (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) are fitted
   automatically: their bones are recognised by name, and the model is turned upright, scaled to the
   character and put in the game's T pose. Hair, skirts and other extra bones follow the nearest body
   bone (they don't swing).
 - Textures: the colour texture of each material, inside the model file or next to it
   (PNG, JPG, TGA, BMP, PSD...).
 - Eyes: the villain's turn red like the originals' if they are a separate material or mesh with
   "eye" or "iris" in its name (EyeWhite, EyeIris...).
 - Keep each model under about 60,000 triangles.
 - If the game is open, changes appear right away (press "Reload" after exporting a model again).
 - If something looks wrong, BepInEx/LogOutput.log has lines starting with [Models] that say
   which bones were recognised.

For a perfect fit (optional, Blender 3.6 or later)
 1. Open the game once with Hot reload on. The "skeletons" folder then gets one skeleton per
    character (Agatha.glb, Berkeley.glb..., plus Traitor.glb and Victim.glb). They only contain
    bones, made from your own copy of the game.
 2. In Blender: File > Import > glTF 2.0, pick the skeleton and delete the tiny mesh
    "CSR_delete_this_mesh".
 3. Fit your model over the bones. Select the model, then the armature (Shift+click), and press
    Ctrl+P > With Automatic Weights. Don't rename the bones.
 4. File > Export > glTF 2.0 (.glb) or FBX, into this folder.

New characters (Mods > Models > New characters)
 - Instead of always replacing someone, a new character joins the draw of every match: each match
   picks 6 of the enabled characters, and original and new ones have the same chance. Choose who
   can appear with the "Character Selection" button in the game's waiting room (the host decides
   for their room; at least 6).
 - It needs a 3D model. Everything else is optional:
     name and lines: without them, it uses those of the character whose slot it takes;
     image: put it in the "images" folder; without one, it's generated from the model;
     animations: without its own, it moves like the character chosen in "Animations of".
 - It always plays like the character whose slot it takes.
 - One of the "Traitor" type joins the draw for the traitor in Project Winter matches instead, and
   plays like the Traitor.

Animations (folder "animations")
 - Put .fbx or .glb animations here (from Mixamo: choose "FBX Binary" and "Without Skin", and
   "In Place" for walks and runs). Any humanoid animation works: it's fitted to the character.
 - In Mods > Models > Animations, choose for each character which animation replaces its idle,
   walk or run. It works with both the game's models and yours.
 - The first animation in each file is used; the game still decides when each one plays.""",
           """CRIMESIGHT Revival - custom cursor
==================================

Your own mouse cursor. The easiest way is to use the launcher: Mods > Settings > Cursor >
"Choose image...", then pick the click point. You can also put the files here yourself:

  cursor.png     the normal cursor, in menus and in matches. A PNG with a transparent background,
                 ideally 32x32 or 64x64 pixels.
  hotspot.txt    optional: the point of cursor.png that clicks, as "x,y" in pixels from the
                 top-left corner (0,0 by default, like an arrow). For a centred 32x32
                 crosshair: 16,16
  other .png     optional: each one replaces the game cursor with the same name (move, run,
                 attack...). The names appear in BepInEx/LogOutput.log, in the lines
                 "[Cursor] the game uses cursor ...".

 - Only you see it.
 - It needs Hot reload (BepInEx) on, in Mods > Settings.
 - It's applied when you open the game from the launcher, or within a few seconds if it's
   already open.
 - To go back to the game's cursor, press "Turn off" in the launcher or empty this folder."""),

    "es": ("""CRIMESIGHT Revival - mods
=========================

Esta es tu carpeta de mods. Todo lo que hay en ella se gestiona desde la ventana Mods del lanzador.

  stamps\\      las imágenes de tus stickers
  avatars\\     las imágenes de tus avatares (para usarlas como imagen de perfil)
  mod.json     opcional: el nombre y el autor que se muestran para tus mods
  models\\      tus modelos 3D y animaciones (mira el README.txt de dentro)
  cursor\\      tu cursor propio (mira el README.txt de dentro)
  music\\       tus canciones
  stages\\      los escenarios que guardas en el Creador de escenarios

Stickers y avatares
 - PNG, JPG, WEBP... Sirve cualquier tamaño: se ajustan solos.
 - Se añaden como nuevos: los stickers y avatares del juego no se cambian nunca.
 - En una sala, todos ven los stickers y avatares de todos los que están en ella.
 - Un sticker no muestra ningún mensaje en la partida salvo que le pongas uno con el botón
   "Mensajes" (Mods > Stickers y avatares). Un número al principio del nombre del archivo (01_) solo sirve
   para ordenar.
 - Los cambios se ven al momento. Los stickers y avatares necesitan la Recarga en caliente
   (BepInEx) activada, en Mods > Ajustes.""",
           """CRIMESIGHT Revival - modelos 3D
===============================

Tus propios modelos 3D y animaciones. Se gestionan desde el lanzador, en Mods > Modelos.
Necesitan la Recarga en caliente (BepInEx) activada, en Mods > Ajustes.

  .fbx / .glb    tus modelos; también vale una subcarpeta con un modelo y sus texturas (útil para
                 lo que descargues: descomprímelo aquí). El nombre de la subcarpeta es el del modelo.
  animations\\    tus animaciones (mira "Animaciones" más abajo)
  images\\        imágenes de retrato para personajes nuevos (mira "Personajes nuevos" más abajo)
  skeletons\\     un esqueleto por personaje, para un ajuste perfecto (mira más abajo)

Modelos
 - Asigna un modelo a un personaje en Mods > Modelos y este sustituirá su aspecto.
 - En una sala, todos ven los modelos de todos los que están en ella (si dos cambian el mismo
   personaje, cuenta el de quien entró antes).
   Para ver a los originales en lugar de los modelos de los demás, desactiva
   "Modelos de los demás jugadores".
 - En tu modelo se ven las animaciones del juego.
 - Los modelos humanoides (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) se
   ajustan solos: sus huesos se reconocen por el nombre, y el modelo se pone de pie, se escala al
   personaje y se coloca en la pose en T del juego. El pelo, las faldas y otros huesos extra siguen
   al hueso del cuerpo más cercano (no se balancean).
 - Texturas: la textura de color de cada material, dentro del archivo del modelo o a su lado
   (PNG, JPG, TGA, BMP, PSD...).
 - Ojos: los del asesino se vuelven rojos como los de los originales si son un material o una malla
   aparte con "eye" o "iris" en el nombre (EyeWhite, EyeIris...).
 - Procura que cada modelo tenga menos de unos 60.000 triángulos.
 - Si el juego está abierto, los cambios se ven al momento (pulsa "Recargar" después de volver a
   exportar un modelo).
 - Si algo se ve mal, BepInEx/LogOutput.log tiene líneas que empiezan por [Models] que dicen qué
   huesos se han reconocido.

Para un ajuste perfecto (opcional, Blender 3.6 o posterior)
 1. Abre el juego una vez con la Recarga en caliente activada. La carpeta "skeletons" recibe
    entonces un esqueleto por personaje (Agatha.glb, Berkeley.glb..., además de Traitor.glb y
    Victim.glb). Solo contienen huesos, sacados de tu propia copia del juego.
 2. En Blender: Archivo > Importar > glTF 2.0, elige el esqueleto y borra la malla pequeñita
    "CSR_delete_this_mesh".
 3. Ajusta tu modelo sobre los huesos. Selecciona el modelo, luego el esqueleto (Mayús+clic), y
    pulsa Ctrl+P > Con pesos automáticos. No cambies el nombre de los huesos.
 4. Archivo > Exportar > glTF 2.0 (.glb) o FBX, en esta carpeta.

Personajes nuevos (Mods > Modelos > Personajes nuevos)
 - En vez de sustituir siempre a alguien, un personaje nuevo entra en el sorteo de cada partida: en
   cada partida salen 6 de los personajes activados, y los originales y los nuevos tienen la misma
   probabilidad. Elige quién puede salir con el botón "Selección de personajes" de la sala de
   espera del juego (decide el anfitrión para su sala; mínimo 6).
 - Necesita un modelo 3D. Todo lo demás es opcional:
     nombre y frases: sin ellos, usa los del personaje cuyo sitio ocupa;
     imagen: ponla en la carpeta "images"; sin ella, se genera a partir del modelo;
     animaciones: sin las suyas, se mueve como el personaje elegido en "Animaciones de".
 - Siempre juega como el personaje cuyo sitio ocupa.
 - Uno de tipo "Traidor" entra en cambio en el sorteo del traidor de las partidas de Project Winter
   y juega como el Traidor.

Animaciones (carpeta "animations")
 - Pon aquí animaciones .fbx o .glb (de Mixamo: elige "FBX Binary" y "Without Skin", e
   "In Place" para andar y correr). Sirve cualquier animación humanoide: se ajusta al personaje.
 - En Mods > Modelos > Animaciones, elige para cada personaje qué animación sustituye a su
   reposo, su andar o su correr. Funciona con los modelos del juego y con los tuyos.
 - Se usa la primera animación de cada archivo; el juego sigue decidiendo cuándo se ve cada una.""",
           """CRIMESIGHT Revival - cursor propio
==================================

Tu propio cursor del ratón. Lo más fácil es usar el lanzador: Mods > Ajustes > Cursor >
"Elegir imagen...", y luego elegir el punto de clic. También puedes poner los archivos aquí tú mismo:

  cursor.png     el cursor normal, en los menús y en la partida. Un PNG con fondo transparente,
                 mejor de 32x32 o 64x64 píxeles.
  hotspot.txt    opcional: el punto de cursor.png que hace clic, como "x,y" en píxeles desde la
                 esquina de arriba a la izquierda (0,0 por defecto, como una flecha). Para una
                 mira centrada de 32x32: 16,16
  otros .png     opcional: cada uno sustituye al cursor del juego que se llama igual (moverse,
                 correr, atacar...). Los nombres salen en BepInEx/LogOutput.log, en las líneas
                 "[Cursor] the game uses cursor ...".

 - Solo lo ves tú.
 - Necesita la Recarga en caliente (BepInEx) activada, en Mods > Ajustes.
 - Se aplica al abrir el juego desde el lanzador, o en unos segundos si ya está abierto.
 - Para volver al cursor del juego, pulsa "Desactivar" en el lanzador o vacía esta carpeta."""),

    "fr": ("""CRIMESIGHT Revival - mods
=========================

Ceci est votre dossier de mods. Tout ce qu'il contient se gère depuis la fenêtre Mods du lanceur.

  stamps\\      les images de vos stickers
  avatars\\     les images de vos avatars (à utiliser comme image de profil)
  mod.json     facultatif : le nom et l'auteur affichés pour vos mods
  models\\      vos modèles 3D et animations (voir le README.txt à l'intérieur)
  cursor\\      votre curseur personnalisé (voir le README.txt à l'intérieur)
  music\\       vos chansons
  stages\\      les scénarios que vous enregistrez dans le Créateur de scénarios

Stickers et avatars
 - PNG, JPG, WEBP... Toutes les tailles conviennent : ils sont ajustés automatiquement.
 - Ils sont ajoutés en plus : les stickers et avatars du jeu ne sont jamais modifiés.
 - Dans un salon, tout le monde voit les stickers et avatars de tous ses joueurs.
 - Un sticker n'affiche aucun message en partie, sauf si vous lui en donnez un avec le bouton
   « Messages » (Mods > Stickers et avatars). Un numéro au début du nom du fichier (01_) sert
   seulement à l'ordre.
 - Les changements apparaissent tout de suite. Stickers et avatars nécessitent le
   Rechargement à chaud (BepInEx) activé, dans Mods > Paramètres.""",
           """CRIMESIGHT Revival - modèles 3D
===============================

Vos propres modèles 3D et animations. Ils se gèrent depuis le lanceur, dans Mods > Modèles.
Ils nécessitent le Rechargement à chaud (BepInEx) activé, dans Mods > Paramètres.

  .fbx / .glb    vos modèles ; un sous-dossier avec un modèle et ses textures fonctionne aussi
                 (pratique pour les téléchargements : décompressez-les ici). Le nom du sous-dossier
                 devient le nom du modèle.
  animations\\    vos animations (voir « Animations » plus bas)
  images\\        images de portrait pour les nouveaux personnages (voir « Nouveaux personnages »)
  skeletons\\     un squelette par personnage, pour un ajustement parfait (voir plus bas)

Modèles
 - Donnez un modèle à un personnage dans Mods > Modèles et il remplace l'apparence de ce personnage.
 - Dans un salon, tout le monde voit les modèles de tous ses joueurs (si deux joueurs changent le
   même personnage, celui arrivé en premier l'emporte).
 - Les animations du jeu sont jouées sur votre modèle.
 - Les modèles humanoïdes (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) sont
   ajustés automatiquement : leurs os sont reconnus par leur nom, et le modèle est redressé, mis à
   l'échelle du personnage et placé dans la pose en T du jeu. Les cheveux, les jupes et les autres
   os supplémentaires suivent l'os du corps le plus proche (ils ne se balancent pas).
 - Textures : la texture de couleur de chaque matériau, dans le fichier du modèle ou à côté
   (PNG, JPG, TGA, BMP, PSD...).
 - Yeux : ceux de l'assassin deviennent rouges comme ceux des originaux s'ils ont leur propre
   matériau ou maillage avec « eye » ou « iris » dans le nom (EyeWhite, EyeIris...).
 - Restez sous environ 60 000 triangles par modèle.
 - Si le jeu est ouvert, les changements apparaissent tout de suite (appuyez sur « Actualiser »
   après avoir réexporté un modèle).
 - Si quelque chose cloche, BepInEx/LogOutput.log contient des lignes commençant par [Models]
   qui indiquent quels os ont été reconnus.

Pour un ajustement parfait (facultatif, Blender 3.6 ou plus récent)
 1. Ouvrez le jeu une fois avec le Rechargement à chaud activé. Le dossier « skeletons » reçoit
    alors un squelette par personnage (Agatha.glb, Berkeley.glb..., plus Traitor.glb et
    Victim.glb). Ils ne contiennent que des os, créés à partir de votre propre copie du jeu.
 2. Dans Blender : Fichier > Importer > glTF 2.0, choisissez le squelette et supprimez le petit
    maillage « CSR_delete_this_mesh ».
 3. Placez votre modèle sur les os. Sélectionnez le modèle, puis l'armature (Maj+clic), et faites
    Ctrl+P > Avec poids automatiques. Ne renommez pas les os.
 4. Fichier > Exporter > glTF 2.0 (.glb) ou FBX, dans ce dossier.

Nouveaux personnages (Mods > Modèles > Nouveaux personnages)
 - Au lieu de toujours remplacer quelqu'un, un nouveau personnage entre dans le tirage de chaque
   partie : chaque partie tire 6 des personnages activés, et les originaux et les nouveaux ont la
   même chance. Choisissez qui peut apparaître avec le bouton « Sélection des personnages » du
   salon d'attente du jeu (l'hôte décide pour son salon ; au moins 6).
 - Il lui faut un modèle 3D. Tout le reste est facultatif :
     nom et répliques : sans eux, il utilise ceux du personnage dont il prend la place ;
     image : mettez-la dans le dossier « images » ; sans image, elle est créée à partir du modèle ;
     animations : sans les siennes, il bouge comme le personnage choisi dans « Animations de ».
 - Il joue toujours comme le personnage dont il prend la place.
 - Un personnage de type « Traître » entre plutôt dans le tirage du traître des parties Project
   Winter et joue comme le Traître.

Animations (dossier « animations »)
 - Mettez ici des animations .fbx ou .glb (depuis Mixamo : choisissez « FBX Binary » et
   « Without Skin », et « In Place » pour les marches et les courses). Toute animation humanoïde
   convient : elle est ajustée au personnage.
 - Dans Mods > Modèles > Animations, choisissez pour chaque personnage quelle animation remplace
   son attente, sa marche ou sa course. Cela fonctionne avec les modèles du jeu comme avec les vôtres.
 - La première animation de chaque fichier est utilisée ; c'est toujours le jeu qui décide quand
   chacune est jouée.""",
           """CRIMESIGHT Revival - curseur personnalisé
=========================================

Votre propre curseur de souris. Le plus simple est de passer par le lanceur : Mods > Paramètres > Curseur >
« Choisir une image... », puis choisissez le point de clic. Vous pouvez aussi mettre les fichiers
ici vous-même :

  cursor.png     le curseur normal, dans les menus et en partie. Un PNG à fond transparent,
                 idéalement de 32x32 ou 64x64 pixels.
  hotspot.txt    facultatif : le point de cursor.png qui clique, sous la forme « x,y » en pixels
                 depuis le coin en haut à gauche (0,0 par défaut, comme une flèche). Pour un
                 viseur centré de 32x32 : 16,16
  autres .png    facultatif : chacun remplace le curseur du jeu qui porte le même nom (se
                 déplacer, courir, attaquer...). Les noms apparaissent dans
                 BepInEx/LogOutput.log, dans les lignes « [Cursor] the game uses cursor ... ».

 - Vous seul le voyez.
 - Il nécessite le Rechargement à chaud (BepInEx) activé, dans Mods > Paramètres.
 - Il s'applique quand vous ouvrez le jeu depuis le lanceur, ou en quelques secondes s'il est
   déjà ouvert.
 - Pour revenir au curseur du jeu, appuyez sur « Désactiver » dans le lanceur ou videz ce dossier."""),

    "it": ("""CRIMESIGHT Revival - mod
========================

Questa è la tua cartella dei mod. Tutto quello che contiene si gestisce dalla finestra Mod del launcher.

  stamps\\      le immagini dei tuoi sticker
  avatars\\     le immagini dei tuoi avatar (da usare come immagine del profilo)
  mod.json     facoltativo: il nome e l'autore mostrati per i tuoi mod
  models\\      i tuoi modelli 3D e animazioni (vedi il README.txt all'interno)
  cursor\\      il tuo cursore personalizzato (vedi il README.txt all'interno)
  music\\       le tue canzoni
  stages\\      gli scenari che salvi nel Creatore di scenari

Sticker e avatar
 - PNG, JPG, WEBP... Va bene qualsiasi dimensione: vengono adattati in automatico.
 - Vengono aggiunti come nuovi: gli sticker e gli avatar del gioco non vengono mai modificati.
 - In una stanza, tutti vedono gli sticker e gli avatar di tutti i presenti.
 - Uno sticker non mostra nessun messaggio in partita, a meno che tu non gliene assegni uno con il
   pulsante "Messaggi" (Mod > Sticker e avatar). Un numero all'inizio del nome del file (01_) serve solo
   per l'ordine.
 - Le modifiche compaiono subito. Sticker e avatar richiedono la Ricarica a caldo (BepInEx)
   attiva, in Mod > Impostazioni.""",
           """CRIMESIGHT Revival - modelli 3D
===============================

I tuoi modelli 3D e animazioni. Si gestiscono dal launcher, in Mod > Modelli.
Richiedono la Ricarica a caldo (BepInEx) attiva, in Mod > Impostazioni.

  .fbx / .glb    i tuoi modelli; va bene anche una sottocartella con un modello e le sue texture
                 (comodo per i download: estraili qui). Il nome della sottocartella diventa il
                 nome del modello.
  animations\\    le tue animazioni (vedi "Animazioni" più sotto)
  images\\        immagini per i ritratti dei nuovi personaggi (vedi "Nuovi personaggi" più sotto)
  skeletons\\     uno scheletro per personaggio, per un adattamento perfetto (vedi più sotto)

Modelli
 - Assegna un modello a un personaggio in Mod > Modelli e sostituirà l'aspetto di quel personaggio.
 - In una stanza, tutti vedono i modelli di tutti i presenti (se due giocatori cambiano lo stesso
   personaggio, vale quello di chi è entrato prima).
 - Sul tuo modello vengono riprodotte le animazioni del gioco.
 - I modelli umanoidi (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) vengono
   adattati in automatico: le ossa vengono riconosciute dal nome, e il modello viene raddrizzato,
   portato alla scala del personaggio e messo nella posa a T del gioco. Capelli, gonne e altre ossa
   extra seguono l'osso del corpo più vicino (non oscillano).
 - Texture: la texture di colore di ogni materiale, dentro il file del modello o accanto
   (PNG, JPG, TGA, BMP, PSD...).
 - Occhi: quelli dell'aggressore diventano rossi come quelli degli originali se sono un materiale o
   una mesh a parte con "eye" o "iris" nel nome (EyeWhite, EyeIris...).
 - Tieni ogni modello sotto i 60.000 triangoli circa.
 - Se il gioco è aperto, le modifiche compaiono subito (premi "Ricarica" dopo aver riesportato
   un modello).
 - Se qualcosa non va, BepInEx/LogOutput.log contiene righe che iniziano con [Models] e indicano
   quali ossa sono state riconosciute.

Per un adattamento perfetto (facoltativo, Blender 3.6 o successivo)
 1. Apri il gioco una volta con la Ricarica a caldo attiva. La cartella "skeletons" riceve allora
    uno scheletro per personaggio (Agatha.glb, Berkeley.glb..., più Traitor.glb e Victim.glb).
    Contengono solo ossa, create dalla tua copia del gioco.
 2. In Blender: File > Importa > glTF 2.0, scegli lo scheletro ed elimina la piccola mesh
    "CSR_delete_this_mesh".
 3. Adatta il tuo modello alle ossa. Seleziona il modello, poi l'armatura (Maiusc+clic), e premi
    Ctrl+P > Con pesi automatici. Non rinominare le ossa.
 4. File > Esporta > glTF 2.0 (.glb) o FBX, in questa cartella.

Nuovi personaggi (Mod > Modelli > Nuovi personaggi)
 - Invece di sostituire sempre qualcuno, un nuovo personaggio entra nel sorteggio di ogni partita:
   ogni partita sceglie 6 dei personaggi attivati, e originali e nuovi hanno la stessa probabilità.
   Scegli chi può comparire con il pulsante "Selezione dei personaggi" nella sala d'attesa del
   gioco (decide l'host per la sua stanza; almeno 6).
 - Serve un modello 3D. Tutto il resto è facoltativo:
     nome e battute: senza, usa quelli del personaggio di cui prende il posto;
     immagine: mettila nella cartella "images"; senza, viene creata dal modello;
     animazioni: senza le sue, si muove come il personaggio scelto in "Animazioni di".
 - Gioca sempre come il personaggio di cui prende il posto.
 - Un personaggio di tipo "Traditore" entra invece nel sorteggio del traditore delle partite di
   Project Winter e gioca come il Traditore.

Animazioni (cartella "animations")
 - Metti qui animazioni .fbx o .glb (da Mixamo: scegli "FBX Binary" e "Without Skin", e
   "In Place" per camminate e corse). Va bene qualsiasi animazione umanoide: viene adattata al
   personaggio.
 - In Mod > Modelli > Animazioni, scegli per ogni personaggio quale animazione sostituisce la sua
   posa d'attesa, la camminata o la corsa. Funziona sia con i modelli del gioco sia con i tuoi.
 - Viene usata la prima animazione di ogni file; è sempre il gioco a decidere quando viene
   riprodotta ciascuna.""",
           """CRIMESIGHT Revival - cursore personalizzato
===========================================

Il tuo cursore del mouse. Il modo più semplice è usare il launcher: Mod > Impostazioni > Cursore >
"Scegli immagine...", poi scegli il punto del clic. Puoi anche mettere i file qui a mano:

  cursor.png     il cursore normale, nei menu e in partita. Un PNG con sfondo trasparente,
                 meglio se 32x32 o 64x64 pixel.
  hotspot.txt    facoltativo: il punto di cursor.png che fa clic, come "x,y" in pixel
                 dall'angolo in alto a sinistra (0,0 di base, come una freccia). Per un mirino
                 centrato di 32x32: 16,16
  altri .png     facoltativo: ognuno sostituisce il cursore del gioco con lo stesso nome
                 (muoversi, correre, attaccare...). I nomi compaiono in BepInEx/LogOutput.log,
                 nelle righe "[Cursor] the game uses cursor ...".

 - Lo vedi solo tu.
 - Richiede la Ricarica a caldo (BepInEx) attiva, in Mod > Impostazioni.
 - Si applica quando apri il gioco dal launcher, o in pochi secondi se è già aperto.
 - Per tornare al cursore del gioco, premi "Disattiva" nel launcher o svuota questa cartella."""),

    "de": ("""CRIMESIGHT Revival - Mods
=========================

Das ist dein Mods-Ordner. Alles darin verwaltest du im Mods-Fenster des Launchers.

  stamps\\      deine Sticker-Bilder
  avatars\\     deine Avatar-Bilder (als Profilbild)
  mod.json     optional: der Name und Autor, die für deine Mods angezeigt werden
  models\\      deine 3D-Modelle und Animationen (siehe die README.txt darin)
  cursor\\      dein eigener Cursor (siehe die README.txt darin)
  music\\       deine Lieder
  stages\\      die Szenarien, die du im Szenario-Editor speicherst

Sticker und Avatare
 - PNG, JPG, WEBP... Jede Größe funktioniert: Sie werden automatisch angepasst.
 - Sie werden als neue hinzugefügt: Die Sticker und Avatare des Spiels werden nie verändert.
 - In einem Raum sehen alle die Sticker und Avatare aller Spieler darin.
 - Ein Sticker zeigt im Spiel keine Nachricht, es sei denn, du gibst ihm eine über die Schaltfläche
   "Nachrichten" (Mods > Sticker & Avatare). Eine Zahl am Anfang des Dateinamens (01_) legt nur die
   Reihenfolge fest.
 - Änderungen erscheinen sofort. Sticker und Avatare brauchen eingeschaltetes Hot Reload (BepInEx),
   unter Mods > Einstellungen.""",
           """CRIMESIGHT Revival - 3D-Modelle
===============================

Deine eigenen 3D-Modelle und Animationen. Du verwaltest sie im Launcher unter Mods > Modelle.
Sie brauchen eingeschaltetes Hot Reload (BepInEx), unter Mods > Einstellungen.

  .fbx / .glb    deine Modelle; ein Unterordner mit einem Modell und seinen Texturen klappt auch
                 (praktisch für Downloads: hier entpacken). Der Name des Unterordners wird zum
                 Namen des Modells.
  animations\\    deine Animationen (siehe "Animationen" unten)
  images\\        Porträtbilder für neue Figuren (siehe "Neue Figuren" unten)
  skeletons\\     ein Skelett pro Figur, für eine perfekte Anpassung (siehe unten)

Modelle
 - Gib einer Figur unter Mods > Modelle ein Modell, und es ersetzt das Aussehen dieser Figur.
 - In einem Raum sehen alle die Modelle aller Spieler darin (ändern zwei dieselbe Figur, zählt,
   wer zuerst da war).
 - Die Animationen des Spiels laufen auf deinem Modell.
 - Humanoide Modelle (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) werden
   automatisch angepasst: Ihre Knochen werden am Namen erkannt, und das Modell wird aufgerichtet,
   auf die Größe der Figur skaliert und in die T-Pose des Spiels gebracht. Haare, Röcke und andere
   zusätzliche Knochen folgen dem nächsten Körperknochen (sie schwingen nicht).
 - Texturen: die Farbtextur jedes Materials, in der Modelldatei oder daneben
   (PNG, JPG, TGA, BMP, PSD...).
 - Augen: Die des Schurken werden rot wie bei den Originalen, wenn sie ein eigenes Material oder
   Mesh mit "eye" oder "iris" im Namen haben (EyeWhite, EyeIris...).
 - Bleib pro Modell unter etwa 60.000 Dreiecken.
 - Ist das Spiel offen, erscheinen Änderungen sofort (nach erneutem Export eines Modells
   "Neu laden" drücken).
 - Wenn etwas falsch aussieht, stehen in BepInEx/LogOutput.log Zeilen mit [Models], die zeigen,
   welche Knochen erkannt wurden.

Für eine perfekte Anpassung (optional, Blender 3.6 oder neuer)
 1. Starte das Spiel einmal mit eingeschaltetem Hot Reload. Der Ordner "skeletons" bekommt dann
    ein Skelett pro Figur (Agatha.glb, Berkeley.glb..., dazu Traitor.glb und Victim.glb). Sie
    enthalten nur Knochen, erstellt aus deiner eigenen Kopie des Spiels.
 2. In Blender: Datei > Importieren > glTF 2.0, wähle das Skelett und lösche das winzige Mesh
    "CSR_delete_this_mesh".
 3. Passe dein Modell an die Knochen an. Wähle das Modell aus, dann das Armature (Umschalt+Klick),
    und drücke Strg+P > Mit automatischen Gewichten. Benenne die Knochen nicht um.
 4. Datei > Exportieren > glTF 2.0 (.glb) oder FBX, in diesen Ordner.

Neue Figuren (Mods > Modelle > Neue Figuren)
 - Statt immer jemanden zu ersetzen, nimmt eine neue Figur an der Auslosung jedes Spiels teil:
   Jedes Spiel wählt 6 der aktivierten Figuren, und Originale und neue haben die gleiche Chance.
   Wer erscheinen kann, legst du mit der Schaltfläche "Figurenauswahl" im Warteraum des Spiels
   fest (der Host entscheidet für seinen Raum; mindestens 6).
 - Sie braucht ein 3D-Modell. Alles andere ist optional:
     Name und Sätze: ohne sie nutzt sie die der Figur, deren Platz sie einnimmt;
     Bild: lege es in den Ordner "images"; ohne Bild wird es aus dem Modell erzeugt;
     Animationen: ohne eigene bewegt sie sich wie die Figur, die unter "Animationen von" gewählt ist.
 - Sie spielt sich immer wie die Figur, deren Platz sie einnimmt.
 - Eine Figur vom Typ "Verräter" kommt stattdessen in Project-Winter-Spielen in die Auslosung des
   Verräters und spielt sich wie der Verräter.

Animationen (Ordner "animations")
 - Lege hier .fbx- oder .glb-Animationen ab (von Mixamo: "FBX Binary" und "Without Skin" wählen,
   und für Gehen und Laufen "In Place"). Jede humanoide Animation funktioniert: Sie wird an
   die Figur angepasst.
 - Unter Mods > Modelle > Animationen wählst du für jede Figur, welche Animation ihr Stehen,
   Gehen oder Laufen ersetzt. Das funktioniert mit den Modellen des Spiels und mit deinen.
 - Verwendet wird die erste Animation jeder Datei; wann welche läuft, entscheidet weiterhin das Spiel.""",
           """CRIMESIGHT Revival - eigener Cursor
===================================

Dein eigener Mauszeiger. Am einfachsten geht es im Launcher: Mods > Einstellungen > Cursor >
"Bild wählen...", dann den Klickpunkt wählen. Du kannst die Dateien auch selbst hier ablegen:

  cursor.png     der normale Cursor, in Menüs und in Spielen. Ein PNG mit transparentem
                 Hintergrund, am besten 32x32 oder 64x64 Pixel.
  hotspot.txt    optional: der Punkt von cursor.png, der klickt, als "x,y" in Pixeln von der
                 oberen linken Ecke (standardmäßig 0,0, wie ein Pfeil). Für ein zentriertes
                 32x32-Fadenkreuz: 16,16
  andere .png    optional: jede ersetzt den gleichnamigen Cursor des Spiels (bewegen, rennen,
                 angreifen...). Die Namen stehen in BepInEx/LogOutput.log, in den Zeilen
                 "[Cursor] the game uses cursor ...".

 - Nur du siehst ihn.
 - Er braucht eingeschaltetes Hot Reload (BepInEx), unter Mods > Einstellungen.
 - Er wird angewendet, wenn du das Spiel über den Launcher startest, oder nach ein paar Sekunden,
   wenn es schon offen ist.
 - Um zum Cursor des Spiels zurückzukehren, drücke im Launcher "Ausschalten" oder leere diesen
   Ordner."""),

    "pt": ("""CRIMESIGHT Revival - mods
=========================

Esta é a sua pasta de mods. Tudo o que há nela é gerenciado pela janela Mods do launcher.

  stamps\\      as imagens dos seus emojis
  avatars\\     as imagens dos seus avatares (para usar como imagem de perfil)
  mod.json     opcional: o nome e o autor mostrados para os seus mods
  models\\      seus modelos 3D e animações (veja o README.txt lá dentro)
  cursor\\      seu cursor próprio (veja o README.txt lá dentro)
  music\\       suas músicas
  stages\\      os cenários que você salva no Criador de cenários

Emojis e avatares
 - PNG, JPG, WEBP... Qualquer tamanho serve: eles são ajustados automaticamente.
 - Eles são adicionados como novos: os emojis e avatares do jogo nunca são alterados.
 - Em uma sala, todos veem os emojis e avatares de todos que estão nela.
 - Um emoji não mostra nenhuma mensagem na partida, a menos que você defina uma com o botão
   "Mensagens" (Mods > Emojis e avatares). Um número no início do nome do arquivo (01_) só define a ordem.
 - As mudanças aparecem na hora. Emojis e avatares precisam da Recarga instantânea (BepInEx)
   ativada, em Mods > Configurações.""",
           """CRIMESIGHT Revival - modelos 3D
===============================

Seus próprios modelos 3D e animações. Eles são gerenciados pelo launcher, em Mods > Modelos.
Precisam da Recarga instantânea (BepInEx) ativada, em Mods > Configurações.

  .fbx / .glb    seus modelos; uma subpasta com um modelo e suas texturas também serve (prático
                 para downloads: descompacte-os aqui). O nome da subpasta vira o nome do modelo.
  animations\\    suas animações (veja "Animações" mais abaixo)
  images\\        imagens de retrato para novos personagens (veja "Novos personagens" mais abaixo)
  skeletons\\     um esqueleto por personagem, para um ajuste perfeito (veja mais abaixo)

Modelos
 - Dê um modelo a um personagem em Mods > Modelos e ele substitui a aparência desse personagem.
 - Em uma sala, todos veem os modelos de todos que estão nela (se dois jogadores mudam o mesmo
   personagem, vale o de quem entrou primeiro).
 - As animações do jogo são reproduzidas no seu modelo.
 - Modelos humanoides (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...) são
   ajustados automaticamente: os ossos são reconhecidos pelo nome, e o modelo é endireitado,
   colocado na escala do personagem e posto na pose em T do jogo. Cabelo, saias e outros ossos
   extras seguem o osso do corpo mais próximo (não balançam).
 - Texturas: a textura de cor de cada material, dentro do arquivo do modelo ou ao lado dele
   (PNG, JPG, TGA, BMP, PSD...).
 - Olhos: os do assassino ficam vermelhos como os dos originais se forem um material ou uma malha
   à parte com "eye" ou "iris" no nome (EyeWhite, EyeIris...).
 - Mantenha cada modelo abaixo de uns 60.000 triângulos.
 - Se o jogo estiver aberto, as mudanças aparecem na hora (aperte "Recarregar" depois de
   exportar um modelo de novo).
 - Se algo parecer errado, BepInEx/LogOutput.log tem linhas começando com [Models] que dizem
   quais ossos foram reconhecidos.

Para um ajuste perfeito (opcional, Blender 3.6 ou mais recente)
 1. Abra o jogo uma vez com a Recarga instantânea ativada. A pasta "skeletons" recebe então um
    esqueleto por personagem (Agatha.glb, Berkeley.glb..., além de Traitor.glb e Victim.glb).
    Eles só têm ossos, feitos a partir da sua própria cópia do jogo.
 2. No Blender: Arquivo > Importar > glTF 2.0, escolha o esqueleto e apague a pequena malha
    "CSR_delete_this_mesh".
 3. Ajuste seu modelo sobre os ossos. Selecione o modelo, depois a armação (Shift+clique), e
    aperte Ctrl+P > Com pesos automáticos. Não renomeie os ossos.
 4. Arquivo > Exportar > glTF 2.0 (.glb) ou FBX, para esta pasta.

Novos personagens (Mods > Modelos > Novos personagens)
 - Em vez de sempre substituir alguém, um novo personagem entra no sorteio de cada partida: cada
   partida escolhe 6 dos personagens ativados, e os originais e os novos têm a mesma chance.
   Escolha quem pode aparecer com o botão "Seleção de personagens" na sala de espera do jogo
   (o host decide pela sua sala; pelo menos 6).
 - Ele precisa de um modelo 3D. Todo o resto é opcional:
     nome e falas: sem eles, usa os do personagem cujo lugar ocupa;
     imagem: coloque-a na pasta "images"; sem ela, é gerada a partir do modelo;
     animações: sem as próprias, ele se move como o personagem escolhido em "Animações de".
 - Ele sempre joga como o personagem cujo lugar ocupa.
 - Um personagem do tipo "Traidor" entra, em vez disso, no sorteio do traidor das partidas de
   Project Winter e joga como o Traidor.

Animações (pasta "animations")
 - Coloque aqui animações .fbx ou .glb (do Mixamo: escolha "FBX Binary" e "Without Skin", e
   "In Place" para caminhadas e corridas). Qualquer animação humanoide serve: ela é ajustada ao
   personagem.
 - Em Mods > Modelos > Animações, escolha para cada personagem qual animação substitui sua pose
   parada, caminhada ou corrida. Funciona com os modelos do jogo e com os seus.
 - É usada a primeira animação de cada arquivo; o jogo continua decidindo quando cada uma é
   reproduzida.""",
           """CRIMESIGHT Revival - cursor próprio
===================================

Seu próprio cursor do mouse. O jeito mais fácil é usar o launcher: Mods > Configurações > Cursor >
"Escolher imagem...", e depois escolha o ponto de clique. Você também pode colocar os arquivos
aqui manualmente:

  cursor.png     o cursor normal, nos menus e nas partidas. Um PNG com fundo transparente, de
                 preferência de 32x32 ou 64x64 pixels.
  hotspot.txt    opcional: o ponto de cursor.png que clica, como "x,y" em pixels a partir do
                 canto superior esquerdo (0,0 por padrão, como uma seta). Para uma mira
                 centralizada de 32x32: 16,16
  outros .png    opcional: cada um substitui o cursor do jogo com o mesmo nome (mover, correr,
                 atacar...). Os nomes aparecem em BepInEx/LogOutput.log, nas linhas
                 "[Cursor] the game uses cursor ...".

 - Só você o vê.
 - Precisa da Recarga instantânea (BepInEx) ativada, em Mods > Configurações.
 - É aplicado quando você abre o jogo pelo launcher, ou em poucos segundos se ele já estiver aberto.
 - Para voltar ao cursor do jogo, aperte "Desativar" no launcher ou esvazie esta pasta."""),

    "ru": ("""CRIMESIGHT Revival — моды
=========================

Это ваша папка модов. Всё, что в ней лежит, настраивается в окне «Моды» лаунчера.

  stamps\\      картинки ваших шаблонов
  avatars\\     картинки ваших аватаров (как изображение профиля)
  mod.json     необязательно: имя и автор, которые показываются для ваших модов
  models\\      ваши 3D-модели и анимации (см. README.txt внутри)
  cursor\\      ваш курсор (см. README.txt внутри)
  music\\       ваши песни
  stages\\      сценарии, которые вы сохраняете в «Редакторе сценариев»

Шаблоны и аватары
 - PNG, JPG, WEBP... Подходит любой размер: они подгоняются автоматически.
 - Они добавляются как новые: шаблоны и аватары игры никогда не меняются.
 - В комнате все видят шаблоны и аватары всех её игроков.
 - Шаблон не показывает сообщение в партии, если вы не зададите его кнопкой «Сообщения»
   (Моды > Шаблоны и аватары). Число в начале имени файла (01_) задаёт только порядок.
 - Изменения появляются сразу. Шаблонам и аватарам нужна включённая «Горячая перезагрузка» (BepInEx)
   в разделе Моды > Настройки.""",
           """CRIMESIGHT Revival — 3D-модели
==============================

Ваши собственные 3D-модели и анимации. Они настраиваются в лаунчере, в разделе Моды > Модели.
Им нужна включённая «Горячая перезагрузка» (BepInEx) в разделе Моды > Настройки.

  .fbx / .glb    ваши модели; подойдёт и подпапка с моделью и её текстурами (удобно для
                 скачанного: распакуйте сюда). Имя подпапки становится именем модели.
  animations\\    ваши анимации (см. «Анимации» ниже)
  images\\        картинки портретов для новых персонажей (см. «Новые персонажи» ниже)
  skeletons\\     по скелету на каждого персонажа, для идеальной подгонки (см. ниже)

Модели
 - Назначьте модель персонажу в разделе Моды > Модели, и она заменит его внешний вид.
 - В комнате все видят модели всех её игроков (если двое меняют одного персонажа, действует
   модель того, кто вошёл раньше).
 - На вашей модели проигрываются анимации игры.
 - Человекоподобные модели (Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD...)
   подгоняются автоматически: кости распознаются по названиям, а модель ставится вертикально,
   масштабируется под персонажа и приводится к T-позе игры. Волосы, юбки и другие лишние кости
   следуют за ближайшей костью тела (не качаются).
 - Текстуры: цветовая текстура каждого материала, внутри файла модели или рядом с ним
   (PNG, JPG, TGA, BMP, PSD...).
 - Глаза: у убийцы они краснеют, как у оригиналов, если это отдельный материал или меш
   с «eye» или «iris» в названии (EyeWhite, EyeIris...).
 - Держите каждую модель в пределах примерно 60 000 треугольников.
 - Если игра открыта, изменения видны сразу (после повторного экспорта модели нажмите «Обновить»).
 - Если что-то выглядит не так, в BepInEx/LogOutput.log есть строки, начинающиеся с [Models], —
   там видно, какие кости распознаны.

Для идеальной подгонки (необязательно, Blender 3.6 или новее)
 1. Один раз запустите игру с включённой «Горячей перезагрузкой». В папке «skeletons» появится по
    скелету на каждого персонажа (Agatha.glb, Berkeley.glb..., а также Traitor.glb и Victim.glb).
    В них только кости, созданные из вашей копии игры.
 2. В Blender: Файл > Импорт > glTF 2.0, выберите скелет и удалите крошечный меш
    «CSR_delete_this_mesh».
 3. Подгоните модель под кости. Выделите модель, затем арматуру (Shift+щелчок) и нажмите
    Ctrl+P > С автоматическими весами. Не переименовывайте кости.
 4. Файл > Экспорт > glTF 2.0 (.glb) или FBX, в эту папку.

Новые персонажи (Моды > Модели > Новые персонажи)
 - Вместо того чтобы всегда кого-то заменять, новый персонаж участвует в жеребьёвке каждой
   партии: в каждой партии выбираются 6 из включённых персонажей, и у оригинальных и новых шансы
   равны. Кто может появиться, выбирается кнопкой «Выбор персонажей» в зале ожидания игры (решает
   хозяин комнаты; минимум 6).
 - Нужна 3D-модель. Всё остальное необязательно:
     имя и реплики: без них используются те, что у персонажа, чьё место он занимает;
     изображение: положите его в папку «images»; без него оно создаётся из модели;
     анимации: без своих он двигается как персонаж, выбранный в «Анимации от».
 - Играет он всегда как персонаж, чьё место занимает.
 - Персонаж типа «Предатель» вместо этого участвует в жеребьёвке предателя в партиях Project
   Winter и играет как Предатель.

Анимации (папка «animations»)
 - Положите сюда анимации .fbx или .glb (из Mixamo: выберите «FBX Binary» и «Without Skin», а для
   ходьбы и бега — «In Place»). Подходит любая человекоподобная анимация: она подгоняется под
   персонажа.
 - В разделе Моды > Модели > Анимации выберите для каждого персонажа, какая анимация заменит его
   стойку, ходьбу или бег. Это работает и с моделями игры, и с вашими.
 - Используется первая анимация в каждом файле; когда какая проигрывается, по-прежнему решает игра.""",
           """CRIMESIGHT Revival — свой курсор
================================

Ваш собственный курсор мыши. Проще всего сделать это через лаунчер: Моды > Настройки > Курсор >
«Выбрать картинку...», затем выберите точку нажатия. Файлы можно положить сюда и вручную:

  cursor.png     обычный курсор, в меню и в партии. PNG с прозрачным фоном, лучше 32x32 или
                 64x64 пикселя.
  hotspot.txt    необязательно: точка cursor.png, которая нажимает, в виде «x,y» в пикселях от
                 левого верхнего угла (по умолчанию 0,0, как у стрелки). Для прицела 32x32 по
                 центру: 16,16
  другие .png    необязательно: каждый заменяет курсор игры с тем же именем (движение, бег,
                 атака...). Имена есть в BepInEx/LogOutput.log, в строках
                 «[Cursor] the game uses cursor ...».

 - Видите его только вы.
 - Нужна включённая «Горячая перезагрузка» (BepInEx) в разделе Моды > Настройки.
 - Применяется, когда вы открываете игру из лаунчера, или через несколько секунд, если игра уже
   открыта.
 - Чтобы вернуть курсор игры, нажмите «Выключить» в лаунчере или очистите эту папку."""),

    "ja": ("""CRIMESIGHT Revival - MOD
========================

ここはあなたのMODフォルダーです。中身はすべてランチャーの「MOD」ウィンドウで管理します。

  stamps\\      スタンプの画像
  avatars\\     アバターの画像（プロフィール画像に使います）
  mod.json     任意：あなたのMODに表示される名前と作者
  models\\      3Dモデルとアニメーション（中の README.txt を参照）
  cursor\\      カーソル変更（中の README.txt を参照）
  music\\       自分の曲
  stages\\      ステージクリエイターで保存したステージ

スタンプとアバター
 - PNG、JPG、WEBP など。サイズは自由で、自動で調整されます。
 - 新しく追加されるので、ゲーム本来のスタンプやアバターは変更されません。
 - ルームでは、全員がルームにいる全員のスタンプとアバターを見ます。
 - スタンプは「メッセージ」ボタン（MOD > スタンプとアバター）で設定しない限り、対戦中にメッセージを
   表示しません。ファイル名の先頭の番号（01_）は並び順にだけ使われます。
 - 変更はすぐに反映されます。MOD > 設定 の「ホットリロード」（BepInEx）をオンにする必要があります。""",
           """CRIMESIGHT Revival - 3Dモデル
=============================

自作の3Dモデルとアニメーションです。ランチャーの MOD > モデル で管理します。
MOD > 設定 の「ホットリロード」（BepInEx）をオンにする必要があります。

  .fbx / .glb    モデル。モデルとテクスチャを入れたサブフォルダーでもかまいません（ダウンロード
                 したものはここに展開すると便利です）。サブフォルダーの名前がモデルの名前になります。
  animations\\    アニメーション（下の「アニメーション」を参照）
  images\\        新キャラクターの肖像画像（下の「新キャラクター」を参照）
  skeletons\\     キャラクターごとの骨格。ぴったり合わせるときに使います（下を参照）

モデル
 - MOD > モデル でキャラクターにモデルを割り当てると、そのキャラクターの見た目が変わります。
 - ルームでは、全員がルームにいる全員のモデルを見ます（同じキャラを2人が変えている場合は、
   先に入った人のものになります）。
 - モデルにはゲームのアニメーションが再生されます。
 - 人型モデル（Mixamo、VRChat/Unity、VRoid、Blender、3ds Max Biped、DAZ、MMD など）は自動で
   合わせられます。ボーンは名前で認識され、モデルはまっすぐ立てられ、キャラクターの大きさに
   合わせてゲームのTポーズになります。髪やスカートなどの追加ボーンは、いちばん近い体の
   ボーンに付いて動きます（揺れません）。
 - テクスチャ：各マテリアルのカラーテクスチャを、モデルファイルの中かその横に
   （PNG、JPG、TGA、BMP、PSD など）。
 - 目：名前に「eye」か「iris」が入った別のマテリアルかメッシュ（EyeWhite、EyeIris など）なら、
   キラーの目が元のキャラと同じように赤くなります。
 - モデル1つにつき三角形は約 60,000 以下にしてください。
 - ゲームが開いていれば変更はすぐに反映されます（モデルをエクスポートし直したら
   「再読み込み」を押してください）。
 - おかしく見えるときは、BepInEx/LogOutput.log の [Models] で始まる行に、どのボーンが
   認識されたかが出ています。

ぴったり合わせるには（任意、Blender 3.6 以降）
 1. 「ホットリロード」をオンにしてゲームを一度開きます。「skeletons」フォルダーに
    キャラクターごとの骨格（Agatha.glb、Berkeley.glb など。ほかに Traitor.glb と Victim.glb）が
    できます。中身はボーンだけで、あなたのゲームから作られています。
 2. Blender で：ファイル > インポート > glTF 2.0 で骨格を選び、小さなメッシュ
    「CSR_delete_this_mesh」を削除します。
 3. モデルをボーンに合わせます。モデルを選択してからアーマチュアを選択（Shift+クリック）し、
    Ctrl+P > 自動のウェイトで を押します。ボーンの名前は変えないでください。
 4. ファイル > エクスポート > glTF 2.0 (.glb) または FBX で、このフォルダーに保存します。

新キャラクター（MOD > モデル > 新キャラクター）
 - 新キャラクターは誰かを常に置き換えるのではなく、対戦ごとの抽選に加わります。対戦ごとに、有効な
   キャラクターから6人が選ばれ、元のキャラクターと新キャラクターの確率は同じです。出られる
   キャラクターはゲームの待機ルームの「キャラクター選択」ボタンで選びます（ルームごとにオーナーが
   決めます。最低6人）。
 - 3Dモデルが必要です。それ以外はすべて任意です：
     名前とセリフ：ない場合は、入れ替わるキャラクターのものを使います。
     画像：「images」フォルダーに入れます。ない場合はモデルから作られます。
     アニメーション：ない場合は「アニメーション元」で選んだキャラクターと同じ動きをします。
 - プレイはいつも、入れ替わるキャラクターと同じです。
 - 種類が「トレイター」のキャラクターは、代わりにProject Winterの対戦のトレイターの抽選に加わり、
   トレイターと同じように行動します。

アニメーション（「animations」フォルダー）
 - .fbx か .glb のアニメーションを入れます（Mixamo では「FBX Binary」と「Without Skin」を選び、
   歩きと走りは「In Place」にします）。人型のアニメーションならどれでも使え、キャラクターに
   合わせられます。
 - MOD > モデル > アニメーション で、キャラクターごとに待機・歩き・走りをどのアニメーションに
   置き換えるか選びます。ゲームのモデルにも自作のモデルにも使えます。
 - 各ファイルの最初のアニメーションが使われます。いつ再生するかは今まで通りゲームが決めます。""",
           """CRIMESIGHT Revival - カーソル変更
=================================

自分だけのマウスカーソルです。いちばん簡単なのはランチャーを使う方法です：MOD > 設定 > カーソル >
「画像を選ぶ...」で画像を選び、クリックする点を選びます。ファイルを自分でここに置くこともできます：

  cursor.png     通常のカーソル（メニューと対戦中）。背景が透明な PNG で、32x32 か 64x64
                 ピクセルがおすすめです。
  hotspot.txt    任意：cursor.png のクリックする点。左上の角からのピクセルで "x,y"
                 （初期値は矢印と同じ 0,0）。32x32 の中央の照準なら：16,16
  ほかの .png    任意：それぞれ、同じ名前のゲームのカーソル（移動、走る、攻撃など）を置き換えます。
                 名前は BepInEx/LogOutput.log の "[Cursor] the game uses cursor ..." の行に出ます。

 - 見えるのは自分だけです。
 - MOD > 設定 の「ホットリロード」（BepInEx）をオンにする必要があります。
 - ランチャーからゲームを開いたときに反映されます。すでに開いていれば数秒で反映されます。
 - ゲームのカーソルに戻すには、ランチャーで「オフにする」を押すか、このフォルダーを空にしてください。"""),

    "ko": ("""CRIMESIGHT Revival - 모드
=========================

이곳은 내 모드 폴더입니다. 안에 있는 모든 것은 런처의 "모드" 창에서 관리합니다.

  stamps\\      스탬프 이미지
  avatars\\     아바타 이미지(프로필 이미지로 사용)
  mod.json     선택: 내 모드에 표시되는 이름과 제작자
  models\\      3D 모델과 애니메이션(안의 README.txt 참고)
  cursor\\      커서 변경(안의 README.txt 참고)
  music\\       내 노래
  stages\\      스테이지 제작기에서 저장한 스테이지

스탬프와 아바타
 - PNG, JPG, WEBP 등. 크기는 상관없으며 자동으로 맞춰집니다.
 - 새것으로 추가되므로 게임 원래의 스탬프와 아바타는 바뀌지 않습니다.
 - 방에서는 모두가 방에 있는 모두의 스탬프와 아바타를 봅니다.
 - 스탬프는 "메시지" 버튼(모드 > 스탬프와 아바타)으로 설정하지 않으면 게임 중에 메시지를 보여 주지
   않습니다. 파일 이름 앞의 번호(01_)는 순서를 정할 때만 쓰입니다.
 - 변경 사항은 바로 반영됩니다. 모드 > 설정의 "실시간 반영"(BepInEx)을 켜야 합니다.""",
           """CRIMESIGHT Revival - 3D 모델
============================

나만의 3D 모델과 애니메이션입니다. 런처의 모드 > 모델에서 관리합니다.
모드 > 설정의 "실시간 반영"(BepInEx)을 켜야 합니다.

  .fbx / .glb    모델. 모델과 텍스처가 든 하위 폴더도 됩니다(내려받은 파일은 여기에 압축을
                 풀면 편합니다). 하위 폴더의 이름이 모델의 이름이 됩니다.
  animations\\    애니메이션(아래 "애니메이션" 참고)
  images\\        새 캐릭터의 초상화 이미지(아래 "새 캐릭터" 참고)
  skeletons\\     캐릭터별 골격. 완벽하게 맞출 때 씁니다(아래 참고)

모델
 - 모드 > 모델에서 캐릭터에게 모델을 지정하면 그 캐릭터의 모습이 바뀝니다.
 - 방에서는 모두가 방에 있는 모두의 모델을 봅니다(두 사람이 같은 캐릭터를 바꿨다면 먼저
   들어온 사람의 것이 적용됩니다).
 - 모델에는 게임의 애니메이션이 재생됩니다.
 - 사람형 모델(Mixamo, VRChat/Unity, VRoid, Blender, 3ds Max Biped, DAZ, MMD 등)은 자동으로
   맞춰집니다. 본은 이름으로 인식되고, 모델은 똑바로 세워져 캐릭터 크기에 맞춰지고 게임의
   T 포즈가 됩니다. 머리카락, 치마 등 추가 본은 가장 가까운 몸 본을 따라갑니다(흔들리지 않습니다).
 - 텍스처: 각 머티리얼의 색상 텍스처를 모델 파일 안이나 그 옆에(PNG, JPG, TGA, BMP, PSD 등).
 - 눈: 이름에 "eye"나 "iris"가 들어간 별도의 머티리얼이나 메시(EyeWhite, EyeIris 등)라면
   킬러의 눈이 원래 캐릭터처럼 빨갛게 변합니다.
 - 모델 하나당 삼각형은 약 60,000개 이하로 하세요.
 - 게임이 열려 있으면 변경 사항이 바로 반영됩니다(모델을 다시 내보낸 뒤에는 "새로고침"을
   누르세요).
 - 이상해 보이면 BepInEx/LogOutput.log의 [Models]로 시작하는 줄에 어떤 본이 인식됐는지
   나옵니다.

완벽하게 맞추려면(선택 사항, Blender 3.6 이상)
 1. "실시간 반영"을 켜고 게임을 한 번 여세요. 그러면 "skeletons" 폴더에 캐릭터별 골격
    (Agatha.glb, Berkeley.glb 등, 그리고 Traitor.glb와 Victim.glb)이 생깁니다. 본만 들어 있으며,
    내 게임에서 만들어집니다.
 2. Blender에서: 파일 > 가져오기 > glTF 2.0으로 골격을 고르고, 작은 메시
    "CSR_delete_this_mesh"를 지우세요.
 3. 모델을 본에 맞추세요. 모델을 선택한 다음 아마추어를 선택(Shift+클릭)하고
    Ctrl+P > 자동 웨이트로를 누르세요. 본 이름은 바꾸지 마세요.
 4. 파일 > 내보내기 > glTF 2.0 (.glb) 또는 FBX로 이 폴더에 저장하세요.

새 캐릭터(모드 > 모델 > 새 캐릭터)
 - 새 캐릭터는 늘 누군가를 대체하는 것이 아니라 매 판의 추첨에 들어갑니다. 매 판 켜 둔 캐릭터 중
   6명이 뽑히며, 원래 캐릭터와 새 캐릭터의 확률은 같습니다. 누가 나올 수 있는지는 게임
   대기실의 "캐릭터 선택" 버튼으로 고릅니다(방마다 방장이 정합니다. 최소 6명).
 - 3D 모델이 필요합니다. 나머지는 모두 선택 사항입니다:
     이름과 대사: 없으면 자리를 대신하는 캐릭터의 것을 씁니다.
     이미지: "images" 폴더에 넣으세요. 없으면 모델에서 만듭니다.
     애니메이션: 없으면 "애니메이션 원본"에서 고른 캐릭터처럼 움직입니다.
 - 플레이는 항상 자리를 대신하는 캐릭터와 같습니다.
 - 종류가 "배신자"인 캐릭터는 대신 Project Winter 대전의 배신자 추첨에 들어가며, 배신자처럼
   움직입니다.

애니메이션("animations" 폴더)
 - .fbx 또는 .glb 애니메이션을 넣으세요(Mixamo에서는 "FBX Binary"와 "Without Skin"을 고르고,
   걷기와 달리기는 "In Place"로). 사람형 애니메이션이면 무엇이든 되며, 캐릭터에 맞춰집니다.
 - 모드 > 모델 > 애니메이션에서 캐릭터마다 대기, 걷기, 달리기를 어떤 애니메이션으로 바꿀지
   고르세요. 게임의 모델에도 내 모델에도 쓸 수 있습니다.
 - 각 파일의 첫 번째 애니메이션이 쓰이며, 언제 재생할지는 여전히 게임이 정합니다.""",
           """CRIMESIGHT Revival - 커서 변경
==============================

나만의 마우스 커서입니다. 가장 쉬운 방법은 런처를 쓰는 것입니다: 모드 > 설정 > 커서 > "이미지 선택..."으로
이미지를 고르고 클릭 지점을 고르세요. 파일을 직접 여기에 넣을 수도 있습니다:

  cursor.png     일반 커서(메뉴와 게임 중). 배경이 투명한 PNG, 32x32 또는 64x64 픽셀 권장.
  hotspot.txt    선택: cursor.png에서 클릭되는 지점, 왼쪽 위 모서리부터의 픽셀로 "x,y"
                 (기본값은 화살표처럼 0,0). 가운데에 있는 32x32 조준점이라면: 16,16
  다른 .png      선택: 각각 이름이 같은 게임 커서(이동, 달리기, 공격 등)를 바꿉니다. 이름은
                 BepInEx/LogOutput.log의 "[Cursor] the game uses cursor ..." 줄에 나옵니다.

 - 나만 볼 수 있습니다.
 - 모드 > 설정의 "실시간 반영"(BepInEx)을 켜야 합니다.
 - 런처에서 게임을 열 때 반영되며, 이미 열려 있으면 몇 초 안에 반영됩니다.
 - 게임 커서로 돌아가려면 런처에서 "끄기"를 누르거나 이 폴더를 비우세요."""),

    "zh-CN": ("""CRIMESIGHT Revival - 模组
=========================

这是你的模组文件夹。里面的一切都在启动器的"模组"窗口中管理。

  stamps\\      你的表情图片
  avatars\\     你的头像图片（用作个人资料图片）
  mod.json     可选：为你的模组显示的名称和作者
  models\\      你的 3D 模型和动画（见里面的 README.txt）
  cursor\\      你的自定义光标（见里面的 README.txt）
  music\\       你的歌曲
  stages\\      你在场景编辑器中保存的场景

表情和头像
 - PNG、JPG、WEBP 等。任何尺寸都可以：会自动调整。
 - 它们会作为新的添加进来：游戏自带的表情和头像永远不会被修改。
 - 在房间里，所有人都能看到房间里所有人的表情和头像。
 - 表情在对战中不会显示消息，除非你用"消息"按钮（模组 > 表情与头像）给它设置一条。
   文件名开头的数字（01_）只用来排序。
 - 更改会立即生效。需要在 模组 > 设置 中开启"热重载"（BepInEx）。""",
              """CRIMESIGHT Revival - 3D 模型
============================

你自己的 3D 模型和动画。在启动器的 模组 > 模型 中管理。
需要在 模组 > 设置 中开启"热重载"（BepInEx）。

  .fbx / .glb    你的模型；也可以是装有模型及其贴图的子文件夹（下载的东西直接解压到这里很方便）。
                 子文件夹的名字就是模型的名字。
  animations\\    你的动画（见下面的"动画"）
  images\\        新角色的肖像图片（见下面的"新角色"）
  skeletons\\     每个角色一个骨架，用于完美贴合（见下文）

模型
 - 在 模组 > 模型 中把模型分配给一个角色，它就会替换那个角色的外观。
 - 在房间里，所有人都能看到房间里所有人的模型（如果两人改了同一个角色，以先进入的人为准）。
 - 你的模型会播放游戏的动画。
 - 人形模型（Mixamo、VRChat/Unity、VRoid、Blender、3ds Max Biped、DAZ、MMD 等）会自动适配：
   按名字识别骨骼，把模型摆正，缩放到角色的大小，并摆成游戏的 T 字姿势。头发、裙子等额外的
   骨骼会跟随最近的身体骨骼（不会摆动）。
 - 贴图：每个材质的颜色贴图，放在模型文件里面或旁边（PNG、JPG、TGA、BMP、PSD 等）。
 - 眼睛：如果是名称中带有 "eye" 或 "iris" 的单独材质或网格（EyeWhite、EyeIris 等），
   杀手的眼睛会像原版角色一样变红。
 - 每个模型请控制在约 60,000 个三角面以内。
 - 如果游戏开着，更改会立即生效（重新导出模型后请按"重新加载"）。
 - 如果看起来不对，BepInEx/LogOutput.log 中以 [Models] 开头的行会显示识别了哪些骨骼。

想要完美贴合（可选，Blender 3.6 或更新版本）
 1. 开启"热重载"后打开一次游戏。之后 "skeletons" 文件夹里会有每个角色的骨架
    （Agatha.glb、Berkeley.glb 等，另外还有 Traitor.glb 和 Victim.glb）。里面只有骨骼，
    由你自己的游戏生成。
 2. 在 Blender 中：文件 > 导入 > glTF 2.0，选择骨架，并删除小网格 "CSR_delete_this_mesh"。
 3. 把你的模型对准骨骼。先选中模型，再选中骨架（Shift+点击），然后按 Ctrl+P > 附带自动权重。
    不要重命名骨骼。
 4. 文件 > 导出 > glTF 2.0 (.glb) 或 FBX，保存到这个文件夹。

新角色（模组 > 模型 > 新角色）
 - 新角色不会总是替换某个人，而是参加每局的抽选：每局从已启用的角色中选出 6 人，原有角色和
   新角色的机会相同。能出场的角色在游戏等待室的"角色选择"按钮里选择（由房主为自己的房间
   决定；至少 6 名）。
 - 需要一个 3D 模型。其他都是可选的：
     名字和台词：没有的话，使用它所顶替的角色的；
     图片：放进 "images" 文件夹；没有的话从模型生成；
     动画：没有自己的动画时，它的动作和"动画来源"中选择的角色一样。
 - 它的玩法总是和它所顶替的角色一样。
 - 类型为"背叛者"的角色则加入Project Winter对战的背叛者抽选，并按背叛者的方式行动。

动画（"animations" 文件夹）
 - 在这里放 .fbx 或 .glb 动画（从 Mixamo 下载时选择 "FBX Binary" 和 "Without Skin"，
   走路和跑步选择 "In Place"）。任何人形动画都可以：会自动适配到角色上。
 - 在 模组 > 模型 > 动画 中，为每个角色选择用哪个动画替换它的待机、走路或跑步。
   游戏的模型和你的模型都可以使用。
 - 使用每个文件中的第一个动画；什么时候播放哪个仍由游戏决定。""",
              """CRIMESIGHT Revival - 自定义光标
===============================

你自己的鼠标光标。最简单的方法是用启动器：模组 > 设置 > 光标 > "选择图片..."，
然后选择点击位置。你也可以自己把文件放在这里：

  cursor.png     普通光标，用于菜单和对战中。背景透明的 PNG，最好是 32x32 或 64x64 像素。
  hotspot.txt    可选：cursor.png 中点击的位置，从左上角算起的像素 "x,y"
                 （默认 0,0，和箭头一样）。居中的 32x32 准星：16,16
  其他 .png      可选：每个都会替换游戏中同名的光标（移动、跑步、攻击等）。名字可以在
                 BepInEx/LogOutput.log 中 "[Cursor] the game uses cursor ..." 这几行里看到。

 - 只有你自己能看到。
 - 需要在 模组 > 设置 中开启"热重载"（BepInEx）。
 - 从启动器打开游戏时生效；如果游戏已经开着，几秒钟内生效。
 - 要恢复游戏的光标，在启动器中按"关闭"，或清空这个文件夹。"""),

    "zh-TW": ("""CRIMESIGHT Revival - 模組
=========================

這是你的模組資料夾。裡面的一切都在啟動器的「模組」視窗中管理。

  stamps\\      你的貼圖圖片
  avatars\\     你的頭像圖片（用作個人資料圖片）
  mod.json     選用：為你的模組顯示的名稱和作者
  models\\      你的 3D 模型和動畫（見裡面的 README.txt）
  cursor\\      你的自訂游標（見裡面的 README.txt）
  music\\       你的歌曲
  stages\\      你在場景編輯器中儲存的場景

貼圖和頭像
 - PNG、JPG、WEBP 等。任何尺寸都可以：會自動調整。
 - 它們會作為新的加入：遊戲內建的貼圖和頭像永遠不會被修改。
 - 在房間裡，所有人都看得到房間內所有人的貼圖和頭像。
 - 貼圖在對戰中不會顯示訊息，除非你用「訊息」按鈕（模組 > 貼圖與頭像）幫它設定一則。
   檔名開頭的數字（01_）只用來排序。
 - 變更會立即生效。需要在 模組 > 設定 中開啟「熱重載」（BepInEx）。""",
              """CRIMESIGHT Revival - 3D 模型
============================

你自己的 3D 模型和動畫。在啟動器的 模組 > 模型 中管理。
需要在 模組 > 設定 中開啟「熱重載」（BepInEx）。

  .fbx / .glb    你的模型；也可以是裝有模型及其貼圖的子資料夾（下載的東西直接解壓縮到這裡很方便）。
                 子資料夾的名稱就是模型的名稱。
  animations\\    你的動畫（見下面的「動畫」）
  images\\        新角色的肖像圖片（見下面的「新角色」）
  skeletons\\     每個角色一個骨架，用於完美貼合（見下文）

模型
 - 在 模組 > 模型 中把模型分配給一個角色，它就會取代那個角色的外觀。
 - 在房間裡，所有人都看得到房間內所有人的模型（如果兩人改了同一個角色，以先進入的人為準）。
 - 你的模型會播放遊戲的動畫。
 - 人形模型（Mixamo、VRChat/Unity、VRoid、Blender、3ds Max Biped、DAZ、MMD 等）會自動適配：
   依名稱辨識骨骼，把模型擺正，縮放到角色的大小，並擺成遊戲的 T 字姿勢。頭髮、裙子等額外的
   骨骼會跟隨最近的身體骨骼（不會擺動）。
 - 貼圖：每個材質的顏色貼圖，放在模型檔案裡面或旁邊（PNG、JPG、TGA、BMP、PSD 等）。
 - 眼睛：如果是名稱中帶有 "eye" 或 "iris" 的獨立材質或網格（EyeWhite、EyeIris 等），
   兇手的眼睛會像原版角色一樣變紅。
 - 每個模型請控制在約 60,000 個三角面以內。
 - 如果遊戲開著，變更會立即生效（重新匯出模型後請按「重新載入」）。
 - 如果看起來不對，BepInEx/LogOutput.log 中以 [Models] 開頭的行會顯示辨識了哪些骨骼。

想要完美貼合（選用，Blender 3.6 或更新版本）
 1. 開啟「熱重載」後開啟一次遊戲。之後 "skeletons" 資料夾裡會有每個角色的骨架
    （Agatha.glb、Berkeley.glb 等，另外還有 Traitor.glb 和 Victim.glb）。裡面只有骨骼，
    由你自己的遊戲產生。
 2. 在 Blender 中：檔案 > 匯入 > glTF 2.0，選擇骨架，並刪除小網格 "CSR_delete_this_mesh"。
 3. 把你的模型對準骨骼。先選取模型，再選取骨架（Shift+點擊），然後按 Ctrl+P > 附帶自動權重。
    不要重新命名骨骼。
 4. 檔案 > 匯出 > glTF 2.0 (.glb) 或 FBX，儲存到這個資料夾。

新角色（模組 > 模型 > 新角色）
 - 新角色不會總是取代某個人，而是參加每局的抽選：每局從已啟用的角色中選出 6 人，原有角色和
   新角色的機會相同。能出場的角色在遊戲等待室的「角色選擇」按鈕裡選擇（由房主為自己的房間
   決定；至少 6 名）。
 - 需要一個 3D 模型。其他都是選用的：
     名稱和台詞：沒有的話，使用它所取代的角色的；
     圖片：放進 "images" 資料夾；沒有的話從模型產生；
     動畫：沒有自己的動畫時，它的動作和「動畫來源」中選擇的角色一樣。
 - 它的玩法總是和它所取代的角色一樣。
 - 類型為「背叛者」的角色則加入Project Winter對戰的背叛者抽選，並按背叛者的方式行動。

動畫（"animations" 資料夾）
 - 在這裡放 .fbx 或 .glb 動畫（從 Mixamo 下載時選擇 "FBX Binary" 和 "Without Skin"，
   走路和跑步選擇 "In Place"）。任何人形動畫都可以：會自動適配到角色上。
 - 在 模組 > 模型 > 動畫 中，為每個角色選擇用哪個動畫取代它的待機、走路或跑步。
   遊戲的模型和你的模型都可以使用。
 - 使用每個檔案中的第一個動畫；什麼時候播放哪個仍由遊戲決定。""",
              """CRIMESIGHT Revival - 自訂游標
=============================

你自己的滑鼠游標。最簡單的方法是用啟動器：模組 > 設定 > 游標 > 「選擇圖片...」，
然後選擇點擊位置。你也可以自己把檔案放在這裡：

  cursor.png     一般游標，用於選單和對戰中。背景透明的 PNG，最好是 32x32 或 64x64 像素。
  hotspot.txt    選用：cursor.png 中點擊的位置，從左上角算起的像素 "x,y"
                 （預設 0,0，和箭頭一樣）。置中的 32x32 準星：16,16
  其他 .png      選用：每個都會取代遊戲中同名的游標（移動、跑步、攻擊等）。名稱可以在
                 BepInEx/LogOutput.log 中 "[Cursor] the game uses cursor ..." 這幾行裡看到。

 - 只有你自己看得到。
 - 需要在 模組 > 設定 中開啟「熱重載」（BepInEx）。
 - 從啟動器開啟遊戲時生效；如果遊戲已經開著，幾秒鐘內生效。
 - 要恢復遊戲的游標，在啟動器中按「關閉」，或清空這個資料夾。"""),
}
for _l, (_mods, _models, _cursor) in _READMES.items():
    S[_l]["mods_readme"] = _mods
    S[_l]["models_readme"] = _models
    S[_l]["cursor_readme"] = _cursor

# --- rejoin after the game closes in Host / Play solo: the session stays open while the match keeps your seat
_KEPT = {
    "en": dict(reopen_game="Reopen game",
               kept_host="Your match goes on: an AI plays for you meanwhile. Press “Reopen game” within {min} min to rejoin it, or end the session.",
               kept_solo="Your match is waiting for you. Press “Reopen game” within {min} min to rejoin it, or end the session.",
               kept_over="The match is no longer waiting for you."),
    "es": dict(reopen_game="Reabrir el juego",
               kept_host="Tu partida sigue: mientras, una IA juega por ti. Pulsa «Reabrir el juego» antes de {min} min para volver a ella, o termina la sesión.",
               kept_solo="Tu partida te espera. Pulsa «Reabrir el juego» antes de {min} min para volver a ella, o termina la sesión.",
               kept_over="La partida ya no te espera."),
    "fr": dict(reopen_game="Rouvrir le jeu",
               kept_host="Votre partie continue : en attendant, une IA joue à votre place. Appuyez sur « Rouvrir le jeu » dans les {min} min pour la rejoindre, ou terminez la session.",
               kept_solo="Votre partie vous attend. Appuyez sur « Rouvrir le jeu » dans les {min} min pour la rejoindre, ou terminez la session.",
               kept_over="La partie ne vous attend plus."),
    "it": dict(reopen_game="Riapri il gioco",
               kept_host="La tua partita continua: nel frattempo un'IA gioca al tuo posto. Premi «Riapri il gioco» entro {min} min per rientrare, oppure termina la sessione.",
               kept_solo="La tua partita ti aspetta. Premi «Riapri il gioco» entro {min} min per rientrare, oppure termina la sessione.",
               kept_over="La partita non ti aspetta più."),
    "de": dict(reopen_game="Spiel erneut öffnen",
               kept_host="Dein Spiel läuft weiter: Solange spielt eine KI für dich. Drücke innerhalb von {min} Min. „Spiel erneut öffnen“, um wieder beizutreten, oder beende die Sitzung.",
               kept_solo="Dein Spiel wartet auf dich. Drücke innerhalb von {min} Min. „Spiel erneut öffnen“, um wieder beizutreten, oder beende die Sitzung.",
               kept_over="Das Spiel wartet nicht mehr auf dich."),
    "pt": dict(reopen_game="Reabrir o jogo",
               kept_host="Sua partida continua: enquanto isso, uma IA joga por você. Pressione “Reabrir o jogo” em até {min} min para voltar, ou encerre a sessão.",
               kept_solo="Sua partida está esperando por você. Pressione “Reabrir o jogo” em até {min} min para voltar, ou encerre a sessão.",
               kept_over="A partida não está mais esperando por você."),
    "ru": dict(reopen_game="Открыть игру снова",
               kept_host="Ваша партия продолжается: пока вас нет, за вас играет ИИ. Нажмите «Открыть игру снова» в течение {min} мин., чтобы вернуться, или завершите сеанс.",
               kept_solo="Ваша партия ждёт вас. Нажмите «Открыть игру снова» в течение {min} мин., чтобы вернуться, или завершите сеанс.",
               kept_over="Партия больше вас не ждёт."),
    "ja": dict(reopen_game="ゲームを再度開く",
               kept_host="対戦は続いています。その間はAIがあなたの代わりにプレイします。{min}分以内に「ゲームを再度開く」を押すと復帰できます。セッションを終了することもできます。",
               kept_solo="対戦はあなたを待っています。{min}分以内に「ゲームを再度開く」を押すと復帰できます。セッションを終了することもできます。",
               kept_over="対戦はもうあなたを待っていません。"),
    "ko": dict(reopen_game="게임 다시 열기",
               kept_host="대전이 계속됩니다. 그동안 AI가 대신 플레이합니다. {min}분 안에 '게임 다시 열기'를 눌러 복귀하거나 세션을 종료하세요.",
               kept_solo="대전이 당신을 기다리고 있습니다. {min}분 안에 '게임 다시 열기'를 눌러 복귀하거나 세션을 종료하세요.",
               kept_over="대전이 더 이상 기다리지 않습니다."),
    "zh-CN": dict(reopen_game="重新打开游戏",
                  kept_host="你的对战仍在进行：在此期间由AI代你游玩。请在{min}分钟内点击“重新打开游戏”重新加入，或结束会话。",
                  kept_solo="你的对战正在等你。请在{min}分钟内点击“重新打开游戏”重新加入，或结束会话。",
                  kept_over="对战已不再等你。"),
    "zh-TW": dict(reopen_game="重新開啟遊戲",
                  kept_host="你的對戰仍在進行：在此期間由AI代你遊玩。請在{min}分鐘內點擊「重新開啟遊戲」重新加入，或結束工作階段。",
                  kept_solo="你的對戰正在等你。請在{min}分鐘內點擊「重新開啟遊戲」重新加入，或結束工作階段。",
                  kept_over="對戰已不再等你。"),
}
for _l, _d in _KEPT.items():
    S[_l].update(_d)

# --- Discord pings for async matches (Custom server, on a server that has them) --------------------
_DISCORD = {
    "en": dict(discord_link="Link Discord", discord_unlink="Unlink Discord",
               discord_off="Link Discord to get a ping when an async match is waiting for you.",
               discord_on="Async match pings go to your Discord account {name}.",
               discord_waiting="Finish signing in to Discord in your browser…",
               discord_page="Discord is linked. You can close this tab and go back to the launcher.",
               discord_cancelled="Discord linking was cancelled.",
               discord_failed="Couldn't link Discord ({err})."),
    "es": dict(discord_link="Vincular Discord", discord_unlink="Desvincular Discord",
               discord_off="Vincula Discord para recibir un aviso cuando una partida asíncrona te esté esperando.",
               discord_on="Los avisos de partidas asíncronas van a tu cuenta de Discord {name}.",
               discord_waiting="Termina de iniciar sesión en Discord en tu navegador…",
               discord_page="Discord está vinculado. Puedes cerrar esta pestaña y volver al launcher.",
               discord_cancelled="Se canceló la vinculación con Discord.",
               discord_failed="No se pudo vincular Discord ({err})."),
    "fr": dict(discord_link="Lier Discord", discord_unlink="Délier Discord",
               discord_off="Liez Discord pour être notifié quand une partie asynchrone vous attend.",
               discord_on="Les notifications des parties asynchrones vont à votre compte Discord {name}.",
               discord_waiting="Terminez la connexion à Discord dans votre navigateur…",
               discord_page="Discord est lié. Vous pouvez fermer cet onglet et revenir au launcher.",
               discord_cancelled="La liaison avec Discord a été annulée.",
               discord_failed="Impossible de lier Discord ({err})."),
    "it": dict(discord_link="Collega Discord", discord_unlink="Scollega Discord",
               discord_off="Collega Discord per ricevere una notifica quando una partita asincrona ti aspetta.",
               discord_on="Le notifiche delle partite asincrone vanno al tuo account Discord {name}.",
               discord_waiting="Completa l'accesso a Discord nel browser…",
               discord_page="Discord è collegato. Puoi chiudere questa scheda e tornare al launcher.",
               discord_cancelled="Il collegamento a Discord è stato annullato.",
               discord_failed="Impossibile collegare Discord ({err})."),
    "de": dict(discord_link="Discord verknüpfen", discord_unlink="Discord trennen",
               discord_off="Verknüpfe Discord, um benachrichtigt zu werden, wenn ein asynchrones Spiel auf dich wartet.",
               discord_on="Benachrichtigungen zu asynchronen Spielen gehen an dein Discord-Konto {name}.",
               discord_waiting="Schließe die Anmeldung bei Discord in deinem Browser ab…",
               discord_page="Discord ist verknüpft. Du kannst diesen Tab schließen und zum Launcher zurückkehren.",
               discord_cancelled="Die Verknüpfung mit Discord wurde abgebrochen.",
               discord_failed="Discord konnte nicht verknüpft werden ({err})."),
    "pt": dict(discord_link="Vincular Discord", discord_unlink="Desvincular Discord",
               discord_off="Vincule o Discord para receber um aviso quando uma partida assíncrona estiver esperando por você.",
               discord_on="Os avisos de partidas assíncronas vão para sua conta do Discord {name}.",
               discord_waiting="Termine de entrar no Discord no seu navegador…",
               discord_page="O Discord está vinculado. Você pode fechar esta aba e voltar ao launcher.",
               discord_cancelled="A vinculação com o Discord foi cancelada.",
               discord_failed="Não foi possível vincular o Discord ({err})."),
    "ru": dict(discord_link="Привязать Discord", discord_unlink="Отвязать Discord",
               discord_off="Привяжите Discord, чтобы получать уведомление, когда асинхронная партия ждёт вас.",
               discord_on="Уведомления об асинхронных партиях приходят на ваш аккаунт Discord {name}.",
               discord_waiting="Завершите вход в Discord в браузере…",
               discord_page="Discord привязан. Можно закрыть эту вкладку и вернуться в лаунчер.",
               discord_cancelled="Привязка Discord отменена.",
               discord_failed="Не удалось привязать Discord ({err})."),
    "ja": dict(discord_link="Discordを連携", discord_unlink="Discordの連携を解除",
               discord_off="Discordを連携すると、非同期対戦があなたを待っているときに通知が届きます。",
               discord_on="非同期対戦の通知はDiscordアカウント {name} に届きます。",
               discord_waiting="ブラウザでDiscordへのサインインを完了してください…",
               discord_page="Discordを連携しました。このタブを閉じてランチャーに戻ってください。",
               discord_cancelled="Discordの連携はキャンセルされました。",
               discord_failed="Discordを連携できませんでした（{err}）。"),
    "ko": dict(discord_link="Discord 연동", discord_unlink="Discord 연동 해제",
               discord_off="Discord를 연동하면 비동기 대전이 당신을 기다릴 때 알림을 받습니다.",
               discord_on="비동기 대전 알림은 Discord 계정 {name}(으)로 전송됩니다.",
               discord_waiting="브라우저에서 Discord 로그인을 완료하세요…",
               discord_page="Discord가 연동되었습니다. 이 탭을 닫고 런처로 돌아가세요.",
               discord_cancelled="Discord 연동이 취소되었습니다.",
               discord_failed="Discord를 연동할 수 없습니다({err})."),
    "zh-CN": dict(discord_link="关联Discord", discord_unlink="取消关联Discord",
                  discord_off="关联Discord后，有异步对战等你时会收到通知。",
                  discord_on="异步对战的通知会发送到你的Discord账号 {name}。",
                  discord_waiting="请在浏览器中完成Discord登录…",
                  discord_page="Discord已关联。你可以关闭此标签页并返回启动器。",
                  discord_cancelled="已取消关联Discord。",
                  discord_failed="无法关联Discord（{err}）。"),
    "zh-TW": dict(discord_link="連結Discord", discord_unlink="取消連結Discord",
                  discord_off="連結Discord後，有非同步對戰等你時會收到通知。",
                  discord_on="非同步對戰的通知會傳送到你的Discord帳號 {name}。",
                  discord_waiting="請在瀏覽器中完成Discord登入…",
                  discord_page="Discord已連結。你可以關閉此分頁並返回啟動器。",
                  discord_cancelled="已取消連結Discord。",
                  discord_failed="無法連結Discord（{err}）。"),
}
for _l, _d in _DISCORD.items():
    S[_l].update(_d)

# New traitors (Mods > Characters): the role choice and what a traitor uses
_TRAITOR_CHARS = {
    "en": dict(chars_role="Role", chars_role_pawn="Character",
               chars_traitor_hint="It can be the traitor in Project Winter matches, with the same chance as the original. Choose who can appear with “Character Selection” in the game's waiting room. It plays like the Traitor and doesn't speak. Its name and image only show in the launcher and in Character Selection.",
               chars_traitor_anims="Without your own animations, it moves like the Traitor."),
    "es": dict(chars_role="Rol", chars_role_pawn="Personaje",
               chars_traitor_hint="Puede ser el traidor en las partidas de Project Winter, con la misma probabilidad que el original. Elige quién puede salir con la “Selección de personajes” de la sala de espera del juego. Juega como el Traidor y no habla. Su nombre y su imagen solo se ven en el lanzador y en la Selección de personajes.",
               chars_traitor_anims="Sin animaciones tuyas, se mueve como el Traidor."),
    "fr": dict(chars_role="Rôle", chars_role_pawn="Personnage",
               chars_traitor_hint="Il peut être le traître dans les parties Project Winter, avec la même chance que l'original. Choisissez qui peut apparaître avec la « Sélection des personnages » du salon d'attente du jeu. Il joue comme le Traître et ne parle pas. Son nom et son image n'apparaissent que dans le lanceur et la Sélection des personnages.",
               chars_traitor_anims="Sans vos propres animations, il bouge comme le Traître."),
    "it": dict(chars_role="Ruolo", chars_role_pawn="Personaggio",
               chars_traitor_hint="Può essere il traditore nelle partite di Project Winter, con la stessa probabilità dell'originale. Scegli chi può comparire con la “Selezione dei personaggi” nella sala d'attesa del gioco. Gioca come il Traditore e non parla. Il nome e l'immagine si vedono solo nel launcher e nella Selezione dei personaggi.",
               chars_traitor_anims="Senza animazioni tue, si muove come il Traditore."),
    "de": dict(chars_role="Rolle", chars_role_pawn="Figur",
               chars_traitor_hint="Er kann in Project-Winter-Spielen der Verräter sein, mit derselben Chance wie das Original. Wer vorkommen kann, wählst du mit der „Figurenauswahl“ im Warteraum des Spiels. Er spielt wie der Verräter und spricht nicht. Name und Bild erscheinen nur im Launcher und in der Figurenauswahl.",
               chars_traitor_anims="Ohne eigene Animationen bewegt er sich wie der Verräter."),
    "pt": dict(chars_role="Papel", chars_role_pawn="Personagem",
               chars_traitor_hint="Ele pode ser o traidor nas partidas de Project Winter, com a mesma chance do original. Escolha quem pode aparecer com a “Seleção de personagens” na sala de espera do jogo. Ele joga como o Traidor e não fala. O nome e a imagem só aparecem no launcher e na Seleção de personagens.",
               chars_traitor_anims="Sem animações suas, ele se move como o Traidor."),
    "ru": dict(chars_role="Роль", chars_role_pawn="Персонаж",
               chars_traitor_hint="Он может быть предателем в партиях Project Winter с тем же шансом, что и оригинал. Кто может появиться, выбирается в «Выборе персонажей» в комнате ожидания игры. Он играет как Предатель и не говорит. Имя и изображение видны только в лаунчере и в выборе персонажей.",
               chars_traitor_anims="Без ваших анимаций он двигается как Предатель."),
    "ja": dict(chars_role="役割", chars_role_pawn="キャラクター",
               chars_traitor_hint="Project Winterの対戦で、オリジナルと同じ確率でトレイターになります。登場できるものは、ゲームの待機ルームの「キャラクター選択」で選べます。トレイターと同じように動き、話しません。名前と画像はランチャーとキャラクター選択にだけ表示されます。",
               chars_traitor_anims="自分のアニメーションがない場合は、トレイターと同じ動きをします。"),
    "ko": dict(chars_role="역할", chars_role_pawn="캐릭터",
               chars_traitor_hint="Project Winter 대전에서 원래 배신자와 같은 확률로 배신자가 될 수 있습니다. 누가 나올 수 있는지는 게임 대기실의 “캐릭터 선택”에서 고르세요. 배신자처럼 플레이하고 말하지 않습니다. 이름과 이미지는 런처와 캐릭터 선택에서만 보입니다.",
               chars_traitor_anims="내 애니메이션이 없으면 배신자처럼 움직입니다."),
    "zh-CN": dict(chars_role="身份", chars_role_pawn="角色",
                  chars_traitor_hint="它可以在 Project Winter 对战中成为背叛者，概率与原版相同。在游戏等待室的“角色选择”中决定谁可以出场。它的玩法与背叛者相同，而且不说话。名字和图片只在启动器和角色选择中显示。",
                  chars_traitor_anims="没有你自己的动画时，它的动作和背叛者一样。"),
    "zh-TW": dict(chars_role="身分", chars_role_pawn="角色",
                  chars_traitor_hint="它可以在 Project Winter 對戰中成為背叛者，機率與原版相同。在遊戲等待室的「角色選擇」中決定誰可以出場。它的玩法與背叛者相同，而且不說話。名字和圖片只在啟動器和角色選擇中顯示。",
                  chars_traitor_anims="沒有你自己的動畫時，它的動作和背叛者一樣。"),
}
for _l, _d in _TRAITOR_CHARS.items():
    S[_l].update(_d)

# Joining a room from the game's room list: if it has mods you don't have, the game asks first (sessions._join_check)
_JOIN_MODS = {
    "en": dict(join_mods_text="This room uses stamps, avatars or 3D models you don't have. To join you need to download them: they're temporary and get deleted when you leave.",
               join_mods_wait="Downloading the room's mods…", join_mods_failed="Couldn't download the room's mods ({err}).",
               join_wait_title="Joining the room", join_wait_room="Waiting for the players in the room to get your stamps, avatars and 3D models…"),
    "es": dict(join_mods_text="Esta sala usa stickers, avatares o modelos 3D que no tienes. Para unirte tienes que descargarlos: son temporales y se borran al salir.",
               join_mods_wait="Descargando los mods de la sala…", join_mods_failed="No se han podido descargar los mods de la sala ({err}).",
               join_wait_title="Entrando en la sala", join_wait_room="Esperando a que los jugadores de la sala reciban tus stickers, avatares y modelos 3D…"),
    "fr": dict(join_mods_text="Ce salon utilise des stickers, des avatars ou des modèles 3D que vous n'avez pas. Pour le rejoindre, vous devez les télécharger : ils sont temporaires et supprimés quand vous partez.",
               join_mods_wait="Téléchargement des mods du salon…", join_mods_failed="Impossible de télécharger les mods du salon ({err}).",
               join_wait_title="Entrée dans le salon", join_wait_room="En attente que les joueurs du salon reçoivent vos stickers, avatars et modèles 3D…"),
    "it": dict(join_mods_text="Questa stanza usa sticker, avatar o modelli 3D che non hai. Per entrare devi scaricarli: sono temporanei e vengono eliminati quando esci.",
               join_mods_wait="Download dei mod della stanza…", join_mods_failed="Impossibile scaricare i mod della stanza ({err}).",
               join_wait_title="Ingresso nella stanza", join_wait_room="In attesa che i giocatori della stanza ricevano i tuoi sticker, avatar e modelli 3D…"),
    "de": dict(join_mods_text="Dieser Raum nutzt Sticker, Avatare oder 3D-Modelle, die du nicht hast. Zum Beitreten musst du sie herunterladen: Sie sind temporär und werden beim Verlassen gelöscht.",
               join_mods_wait="Mods des Raums werden heruntergeladen…", join_mods_failed="Die Mods des Raums konnten nicht heruntergeladen werden ({err}).",
               join_wait_title="Raum wird betreten", join_wait_room="Warte, bis die Spieler im Raum deine Sticker, Avatare und 3D-Modelle haben…"),
    "pt": dict(join_mods_text="Esta sala usa emojis, avatares ou modelos 3D que você não tem. Para entrar, você precisa baixá-los: são temporários e apagados quando você sai.",
               join_mods_wait="Baixando os mods da sala…", join_mods_failed="Não foi possível baixar os mods da sala ({err}).",
               join_wait_title="Entrando na sala", join_wait_room="Esperando os jogadores da sala receberem seus emojis, avatares e modelos 3D…"),
    "ru": dict(join_mods_text="В этой комнате есть шаблоны, аватары или 3D-модели, которых у вас нет. Чтобы войти, их нужно скачать: они временные и удаляются, когда вы выходите.",
               join_mods_wait="Скачиваются моды комнаты…", join_mods_failed="Не удалось скачать моды комнаты ({err}).",
               join_wait_title="Вход в комнату", join_wait_room="Ждём, пока игроки в комнате получат ваши шаблоны, аватары и 3D-модели…"),
    "ja": dict(join_mods_text="このルームには、あなたが持っていないスタンプ、アバター、または3Dモデルがあります。参加するにはダウンロードが必要です。一時ファイルなので、退出すると削除されます。",
               join_mods_wait="ルームのMODをダウンロードしています…", join_mods_failed="ルームのMODをダウンロードできませんでした（{err}）。",
               join_wait_title="ルームに参加中", join_wait_room="ルームのプレイヤーにあなたのスタンプ、アバター、3Dモデルが届くのを待っています…"),
    "ko": dict(join_mods_text="이 방에는 가지고 있지 않은 스탬프, 아바타 또는 3D 모델이 있습니다. 참가하려면 내려받아야 하며, 임시 파일이라 나가면 삭제됩니다.",
               join_mods_wait="방의 모드를 내려받는 중…", join_mods_failed="방의 모드를 내려받지 못했습니다({err}).",
               join_wait_title="방에 참가하는 중", join_wait_room="방의 플레이어들이 내 스탬프, 아바타, 3D 모델을 받을 때까지 기다리는 중…"),
    "zh-CN": dict(join_mods_text="这个房间使用了你没有的表情、头像或3D模型。要加入就需要下载它们：这些是临时文件，离开后会被删除。",
                  join_mods_wait="正在下载房间的模组…", join_mods_failed="无法下载房间的模组（{err}）。",
                  join_wait_title="正在加入房间", join_wait_room="正在等待房间里的玩家收到你的表情、头像和3D模型…"),
    "zh-TW": dict(join_mods_text="這個房間使用了你沒有的貼圖、頭像或3D模型。要加入就需要下載它們：這些是暫時檔案，離開後會被刪除。",
                  join_mods_wait="正在下載房間的模組…", join_mods_failed="無法下載房間的模組（{err}）。",
                  join_wait_title="正在加入房間", join_wait_room="正在等待房間裡的玩家收到你的貼圖、頭像和3D模型…"),
}
for _l, _d in _JOIN_MODS.items():
    S[_l].update(_d)

# --- the scenario catalog: the Scenario Creator's Browse tab and its Publish button (webapp.catalog_*) ------------------
_CATALOG = {
    "en": dict(
        stage_tab_create="Create", stage_tab_browse="Browse",
        cat_search_ph="Search by name or author",
        cat_sort_new="Newest", cat_sort_popular="Most downloaded", cat_count="Scenarios: {n}",
        cat_by="by {author}", cat_based_on="Based on {name} by {author}",
        cat_get="Get", cat_have="In your list", cat_update="Update", cat_edited="Your copy has changes",
        cat_yours="Yours", cat_open="Open in the Creator", cat_remove="Remove from the catalog",
        cat_remove_q="Take {name} out of the catalog? Players who already got it keep their copy, and so do you.",
        cat_removed="Taken out of the catalog.",
        cat_publish="Publish", cat_publish_q="Publish {name} to the catalog? Everyone will be able to find it in Browse and get a copy.",
        cat_published="Published. Everyone can find it in Browse now.", cat_updated="Update published.",
        cat_got="{name} is in your scenarios now.", cat_got_update="{name} is up to date now.",
        cat_empty="No scenarios here yet. Be the first: open one of yours in Create and press Publish.",
        cat_none_found="Nothing matches your search.", cat_loading="Loading the catalog…", cat_more="Load more",
        cat_save_first="Save your changes first, then publish.", cat_fix_first="Fix the problems marked in red before publishing.",
        cat_no_server="no community server keeps it right now",
        cat_err_unreachable="Couldn't reach the scenario catalog ({err}). Try again later.",
        cat_err_duplicate="That scenario is already in the catalog: {name} by {author}. Change something to publish your own version.",
        cat_err_removed="This scenario was taken out of the catalog, so it can't be published again.",
        cat_err_too_many="You can have {n} scenarios in the catalog. Remove one of yours first.",
        cat_err_key="This launcher doesn't have the key for that scenario, so it can't change it. If you lost it, ask on Discord to have it removed.",
        cat_err_not_found="That scenario isn't in the catalog anymore.",
        cat_err_bad_layout="The catalog didn't accept that scenario.", cat_err_other="The catalog said no ({err}).",
        cat_badge_own="Published in the catalog", cat_badge_got="From the catalog",
        cat_published_on="Published {date}", cat_updated_on="Updated {date}", cat_downloads="Downloads: {n}",
        cat_edited_hint="Your copy has changes of its own, so it doesn't get this scenario's updates.",
        cat_broken="This scenario doesn't work with your copy of the game."),
    "es": dict(
        stage_tab_create="Crear", stage_tab_browse="Explorar",
        cat_search_ph="Buscar por nombre o autor",
        cat_sort_new="Más recientes", cat_sort_popular="Más descargados", cat_count="Escenarios: {n}",
        cat_by="de {author}", cat_based_on="Basado en {name} de {author}",
        cat_get="Obtener", cat_have="En tu lista", cat_update="Actualizar", cat_edited="Tu copia tiene cambios",
        cat_yours="Tuyo", cat_open="Abrir en el creador", cat_remove="Quitar del catálogo",
        cat_remove_q="¿Quitar {name} del catálogo? Quien ya lo tenga conserva su copia, y tú también.",
        cat_removed="Quitado del catálogo.",
        cat_publish="Publicar", cat_publish_q="¿Publicar {name} en el catálogo? Cualquiera podrá encontrarlo en Explorar y obtener una copia.",
        cat_published="Publicado. Ya aparece en Explorar para todo el mundo.", cat_updated="Actualización publicada.",
        cat_got="{name} ya está en tus escenarios.", cat_got_update="{name} ya está al día.",
        cat_empty="Aún no hay escenarios. Sé quien publique el primero: abre uno tuyo en Crear y pulsa Publicar.",
        cat_none_found="Nada coincide con tu búsqueda.", cat_loading="Cargando el catálogo…", cat_more="Cargar más",
        cat_save_first="Guarda tus cambios antes de publicar.", cat_fix_first="Arregla los problemas marcados en rojo antes de publicar.",
        cat_no_server="ahora mismo ningún servidor de la comunidad lo tiene",
        cat_err_unreachable="No se ha podido conectar con el catálogo de escenarios ({err}). Inténtalo más tarde.",
        cat_err_duplicate="Ese escenario ya está en el catálogo: {name} de {author}. Cambia algo para publicar tu propia versión.",
        cat_err_removed="Este escenario se quitó del catálogo, así que no se puede volver a publicar.",
        cat_err_too_many="Puedes tener {n} escenarios en el catálogo. Quita antes uno de los tuyos.",
        cat_err_key="Este lanzador no tiene la clave de ese escenario, así que no puede cambiarlo. Si la perdiste, pide en Discord que lo quiten.",
        cat_err_not_found="Ese escenario ya no está en el catálogo.",
        cat_err_bad_layout="El catálogo no ha aceptado ese escenario.", cat_err_other="El catálogo ha dicho que no ({err}).",
        cat_badge_own="Publicado en el catálogo", cat_badge_got="Del catálogo",
        cat_published_on="Publicado el {date}", cat_updated_on="Actualizado el {date}", cat_downloads="Descargas: {n}",
        cat_edited_hint="Tu copia tiene cambios propios, así que no recibe las actualizaciones de este escenario.",
        cat_broken="Este escenario no funciona con tu copia del juego."),
    "fr": dict(
        stage_tab_create="Créer", stage_tab_browse="Parcourir",
        cat_search_ph="Rechercher par nom ou auteur",
        cat_sort_new="Plus récents", cat_sort_popular="Plus téléchargés", cat_count="Scénarios : {n}",
        cat_by="par {author}", cat_based_on="Basé sur {name} par {author}",
        cat_get="Obtenir", cat_have="Dans votre liste", cat_update="Mettre à jour", cat_edited="Votre copie est modifiée",
        cat_yours="À vous", cat_open="Ouvrir dans le créateur", cat_remove="Retirer du catalogue",
        cat_remove_q="Retirer {name} du catalogue ? Les joueurs qui l'ont déjà gardent leur copie, et vous aussi.",
        cat_removed="Retiré du catalogue.",
        cat_publish="Publier", cat_publish_q="Publier {name} dans le catalogue ? Tout le monde pourra le trouver dans Parcourir et en obtenir une copie.",
        cat_published="Publié. Tout le monde le trouve maintenant dans Parcourir.", cat_updated="Mise à jour publiée.",
        cat_got="{name} est maintenant dans vos scénarios.", cat_got_update="{name} est maintenant à jour.",
        cat_empty="Aucun scénario pour l'instant. Soyez le premier : ouvrez l'un des vôtres dans Créer et appuyez sur Publier.",
        cat_none_found="Rien ne correspond à votre recherche.", cat_loading="Chargement du catalogue…", cat_more="Afficher plus",
        cat_save_first="Enregistrez d'abord vos modifications, puis publiez.", cat_fix_first="Corrigez les problèmes en rouge avant de publier.",
        cat_no_server="aucun serveur communautaire ne l'a pour le moment",
        cat_err_unreachable="Impossible de joindre le catalogue de scénarios ({err}). Réessayez plus tard.",
        cat_err_duplicate="Ce scénario est déjà dans le catalogue : {name} par {author}. Modifiez quelque chose pour publier votre propre version.",
        cat_err_removed="Ce scénario a été retiré du catalogue, il ne peut donc pas être republié.",
        cat_err_too_many="Vous pouvez avoir {n} scénarios dans le catalogue. Retirez d'abord l'un des vôtres.",
        cat_err_key="Ce lanceur n'a pas la clé de ce scénario, il ne peut donc pas le modifier. Si vous l'avez perdue, demandez sur Discord qu'il soit retiré.",
        cat_err_not_found="Ce scénario n'est plus dans le catalogue.",
        cat_err_bad_layout="Le catalogue n'a pas accepté ce scénario.", cat_err_other="Le catalogue a refusé ({err}).",
        cat_badge_own="Publié dans le catalogue", cat_badge_got="Du catalogue",
        cat_published_on="Publié le {date}", cat_updated_on="Mis à jour le {date}", cat_downloads="Téléchargements : {n}",
        cat_edited_hint="Votre copie a ses propres modifications, elle ne reçoit donc pas les mises à jour de ce scénario.",
        cat_broken="Ce scénario ne fonctionne pas avec votre copie du jeu."),
    "it": dict(
        stage_tab_create="Crea", stage_tab_browse="Sfoglia",
        cat_search_ph="Cerca per nome o autore",
        cat_sort_new="Più recenti", cat_sort_popular="Più scaricati", cat_count="Scenari: {n}",
        cat_by="di {author}", cat_based_on="Basato su {name} di {author}",
        cat_get="Ottieni", cat_have="Nella tua lista", cat_update="Aggiorna", cat_edited="La tua copia è modificata",
        cat_yours="Tuo", cat_open="Apri nel creatore", cat_remove="Togli dal catalogo",
        cat_remove_q="Togliere {name} dal catalogo? Chi lo ha già tiene la sua copia, e anche tu.",
        cat_removed="Tolto dal catalogo.",
        cat_publish="Pubblica", cat_publish_q="Pubblicare {name} nel catalogo? Chiunque potrà trovarlo in Sfoglia e ottenerne una copia.",
        cat_published="Pubblicato. Ora tutti lo trovano in Sfoglia.", cat_updated="Aggiornamento pubblicato.",
        cat_got="{name} ora è tra i tuoi scenari.", cat_got_update="{name} ora è aggiornato.",
        cat_empty="Ancora nessuno scenario. Sii il primo: apri uno dei tuoi in Crea e premi Pubblica.",
        cat_none_found="Nessun risultato per la tua ricerca.", cat_loading="Caricamento del catalogo…", cat_more="Carica altri",
        cat_save_first="Salva prima le modifiche, poi pubblica.", cat_fix_first="Correggi i problemi segnati in rosso prima di pubblicare.",
        cat_no_server="al momento nessun server della community lo ha",
        cat_err_unreachable="Impossibile raggiungere il catalogo degli scenari ({err}). Riprova più tardi.",
        cat_err_duplicate="Questo scenario è già nel catalogo: {name} di {author}. Cambia qualcosa per pubblicare la tua versione.",
        cat_err_removed="Questo scenario è stato tolto dal catalogo, quindi non può essere ripubblicato.",
        cat_err_too_many="Puoi avere {n} scenari nel catalogo. Togline prima uno dei tuoi.",
        cat_err_key="Questo launcher non ha la chiave di quello scenario, quindi non può modificarlo. Se l'hai persa, chiedi su Discord di toglierlo.",
        cat_err_not_found="Quello scenario non è più nel catalogo.",
        cat_err_bad_layout="Il catalogo non ha accettato quello scenario.", cat_err_other="Il catalogo ha rifiutato ({err}).",
        cat_badge_own="Pubblicato nel catalogo", cat_badge_got="Dal catalogo",
        cat_published_on="Pubblicato il {date}", cat_updated_on="Aggiornato il {date}", cat_downloads="Download: {n}",
        cat_edited_hint="La tua copia ha modifiche proprie, quindi non riceve gli aggiornamenti di questo scenario.",
        cat_broken="Questo scenario non funziona con la tua copia del gioco."),
    "de": dict(
        stage_tab_create="Erstellen", stage_tab_browse="Durchsuchen",
        cat_search_ph="Nach Name oder Autor suchen",
        cat_sort_new="Neueste", cat_sort_popular="Meistgeladen", cat_count="Szenarien: {n}",
        cat_by="von {author}", cat_based_on="Basiert auf {name} von {author}",
        cat_get="Holen", cat_have="In deiner Liste", cat_update="Aktualisieren", cat_edited="Deine Kopie ist geändert",
        cat_yours="Deins", cat_open="Im Editor öffnen", cat_remove="Aus dem Katalog entfernen",
        cat_remove_q="{name} aus dem Katalog entfernen? Wer es schon hat, behält seine Kopie, du auch.",
        cat_removed="Aus dem Katalog entfernt.",
        cat_publish="Veröffentlichen", cat_publish_q="{name} im Katalog veröffentlichen? Alle können es dann unter Durchsuchen finden und eine Kopie holen.",
        cat_published="Veröffentlicht. Alle finden es jetzt unter Durchsuchen.", cat_updated="Update veröffentlicht.",
        cat_got="{name} ist jetzt in deinen Szenarien.", cat_got_update="{name} ist jetzt aktuell.",
        cat_empty="Noch keine Szenarien. Sei der Erste: Öffne eins von deinen unter Erstellen und drücke Veröffentlichen.",
        cat_none_found="Nichts passt zu deiner Suche.", cat_loading="Katalog wird geladen…", cat_more="Mehr laden",
        cat_save_first="Speichere zuerst deine Änderungen, dann veröffentliche.", cat_fix_first="Behebe vor dem Veröffentlichen die rot markierten Probleme.",
        cat_no_server="gerade hat ihn kein Community-Server",
        cat_err_unreachable="Der Szenario-Katalog ist nicht erreichbar ({err}). Versuche es später noch einmal.",
        cat_err_duplicate="Dieses Szenario ist schon im Katalog: {name} von {author}. Ändere etwas, um deine eigene Version zu veröffentlichen.",
        cat_err_removed="Dieses Szenario wurde aus dem Katalog entfernt und kann nicht erneut veröffentlicht werden.",
        cat_err_too_many="Du kannst {n} Szenarien im Katalog haben. Entferne zuerst eins von deinen.",
        cat_err_key="Dieser Launcher hat den Schlüssel für dieses Szenario nicht und kann es deshalb nicht ändern. Falls du ihn verloren hast, bitte auf Discord darum, es zu entfernen.",
        cat_err_not_found="Dieses Szenario ist nicht mehr im Katalog.",
        cat_err_bad_layout="Der Katalog hat dieses Szenario nicht angenommen.", cat_err_other="Der Katalog hat abgelehnt ({err}).",
        cat_badge_own="Im Katalog veröffentlicht", cat_badge_got="Aus dem Katalog",
        cat_published_on="Veröffentlicht am {date}", cat_updated_on="Aktualisiert am {date}", cat_downloads="Downloads: {n}",
        cat_edited_hint="Deine Kopie hat eigene Änderungen und bekommt deshalb keine Updates dieses Szenarios.",
        cat_broken="Dieses Szenario funktioniert nicht mit deiner Version des Spiels."),
    "pt": dict(
        stage_tab_create="Criar", stage_tab_browse="Explorar",
        cat_search_ph="Buscar por nome ou autor",
        cat_sort_new="Mais recentes", cat_sort_popular="Mais baixados", cat_count="Cenários: {n}",
        cat_by="de {author}", cat_based_on="Baseado em {name} de {author}",
        cat_get="Obter", cat_have="Na sua lista", cat_update="Atualizar", cat_edited="Sua cópia tem alterações",
        cat_yours="Seu", cat_open="Abrir no criador", cat_remove="Tirar do catálogo",
        cat_remove_q="Tirar {name} do catálogo? Quem já tem fica com a cópia, e você também.",
        cat_removed="Tirado do catálogo.",
        cat_publish="Publicar", cat_publish_q="Publicar {name} no catálogo? Todos poderão encontrá-lo em Explorar e obter uma cópia.",
        cat_published="Publicado. Agora todos o encontram em Explorar.", cat_updated="Atualização publicada.",
        cat_got="{name} agora está nos seus cenários.", cat_got_update="{name} agora está atualizado.",
        cat_empty="Ainda não há cenários. Seja o primeiro: abra um dos seus em Criar e aperte Publicar.",
        cat_none_found="Nada corresponde à sua busca.", cat_loading="Carregando o catálogo…", cat_more="Carregar mais",
        cat_save_first="Salve suas alterações primeiro e depois publique.", cat_fix_first="Corrija os problemas marcados em vermelho antes de publicar.",
        cat_no_server="nenhum servidor da comunidade o tem agora",
        cat_err_unreachable="Não foi possível acessar o catálogo de cenários ({err}). Tente mais tarde.",
        cat_err_duplicate="Esse cenário já está no catálogo: {name} de {author}. Mude algo para publicar sua própria versão.",
        cat_err_removed="Esse cenário foi tirado do catálogo e não pode ser publicado de novo.",
        cat_err_too_many="Você pode ter {n} cenários no catálogo. Tire um dos seus primeiro.",
        cat_err_key="Este launcher não tem a chave desse cenário, então não pode alterá-lo. Se você a perdeu, peça no Discord para removê-lo.",
        cat_err_not_found="Esse cenário não está mais no catálogo.",
        cat_err_bad_layout="O catálogo não aceitou esse cenário.", cat_err_other="O catálogo recusou ({err}).",
        cat_badge_own="Publicado no catálogo", cat_badge_got="Do catálogo",
        cat_published_on="Publicado em {date}", cat_updated_on="Atualizado em {date}", cat_downloads="Downloads: {n}",
        cat_edited_hint="Sua cópia tem alterações próprias, então não recebe as atualizações deste cenário.",
        cat_broken="Este cenário não funciona com a sua cópia do jogo."),
    "ru": dict(
        stage_tab_create="Создать", stage_tab_browse="Обзор",
        cat_search_ph="Поиск по названию или автору",
        cat_sort_new="Новые", cat_sort_popular="Популярные", cat_count="Сценариев: {n}",
        cat_by="автор: {author}", cat_based_on="Основан на «{name}» ({author})",
        cat_get="Получить", cat_have="В вашем списке", cat_update="Обновить", cat_edited="Ваша копия изменена",
        cat_yours="Ваш", cat_open="Открыть в редакторе", cat_remove="Убрать из каталога",
        cat_remove_q="Убрать «{name}» из каталога? У тех, кто уже его получил, копия останется, и у вас тоже.",
        cat_removed="Убрано из каталога.",
        cat_publish="Опубликовать", cat_publish_q="Опубликовать «{name}» в каталоге? Любой сможет найти его в обзоре и получить копию.",
        cat_published="Опубликовано. Теперь его видят все в обзоре.", cat_updated="Обновление опубликовано.",
        cat_got="«{name}» теперь в ваших сценариях.", cat_got_update="«{name}» обновлён.",
        cat_empty="Сценариев пока нет. Будьте первым: откройте свой во вкладке «Создать» и нажмите «Опубликовать».",
        cat_none_found="Ничего не найдено.", cat_loading="Загрузка каталога…", cat_more="Показать ещё",
        cat_save_first="Сначала сохраните изменения, затем публикуйте.", cat_fix_first="Перед публикацией исправьте проблемы, отмеченные красным.",
        cat_no_server="сейчас его нет ни на одном сервере сообщества",
        cat_err_unreachable="Не удалось подключиться к каталогу сценариев ({err}). Попробуйте позже.",
        cat_err_duplicate="Этот сценарий уже есть в каталоге: «{name}» ({author}). Измените что-нибудь, чтобы опубликовать свою версию.",
        cat_err_removed="Этот сценарий убран из каталога, опубликовать его снова нельзя.",
        cat_err_too_many="В каталоге может быть {n} ваших сценариев. Сначала уберите один из них.",
        cat_err_key="У этого лаунчера нет ключа от этого сценария, поэтому изменить его нельзя. Если вы потеряли ключ, попросите в Discord убрать сценарий.",
        cat_err_not_found="Этого сценария больше нет в каталоге.",
        cat_err_bad_layout="Каталог не принял этот сценарий.", cat_err_other="Каталог отказал ({err}).",
        cat_badge_own="Опубликован в каталоге", cat_badge_got="Из каталога",
        cat_published_on="Опубликован: {date}", cat_updated_on="Обновлён: {date}", cat_downloads="Загрузок: {n}",
        cat_edited_hint="В вашей копии есть свои изменения, поэтому она не получает обновления этого сценария.",
        cat_broken="Этот сценарий не работает с вашей версией игры."),
    "ja": dict(
        stage_tab_create="作成", stage_tab_browse="さがす",
        cat_search_ph="名前または作者で検索",
        cat_sort_new="新着順", cat_sort_popular="ダウンロード数順", cat_count="ステージ数：{n}",
        cat_by="作者：{author}", cat_based_on="{author}の「{name}」が元",
        cat_get="入手", cat_have="リストにあります", cat_update="更新", cat_edited="コピーを変更済み",
        cat_yours="自分のステージ", cat_open="クリエイターで開く", cat_remove="カタログから外す",
        cat_remove_q="「{name}」をカタログから外しますか？ すでに入手した人もあなたも、コピーはそのまま残ります。",
        cat_removed="カタログから外しました。",
        cat_publish="公開", cat_publish_q="「{name}」をカタログに公開しますか？ 誰でも「さがす」で見つけてコピーを入手できるようになります。",
        cat_published="公開しました。「さがす」で誰でも見つけられます。", cat_updated="更新を公開しました。",
        cat_got="「{name}」があなたのステージに追加されました。", cat_got_update="「{name}」を最新にしました。",
        cat_empty="まだステージがありません。最初の一人になりましょう：「作成」で自分のステージを開き、「公開」を押してください。",
        cat_none_found="一致するステージがありません。", cat_loading="カタログを読み込んでいます…", cat_more="さらに表示",
        cat_save_first="先に変更を保存してから公開してください。", cat_fix_first="公開する前に、赤で示された問題を直してください。",
        cat_no_server="現在それを持つコミュニティサーバーがありません",
        cat_err_unreachable="ステージカタログに接続できませんでした（{err}）。あとでもう一度お試しください。",
        cat_err_duplicate="そのステージはすでにカタログにあります：{author}の「{name}」。自分のバージョンを公開するには、どこかを変えてください。",
        cat_err_removed="このステージはカタログから外されたため、もう一度公開することはできません。",
        cat_err_too_many="カタログに置けるステージは{n}件までです。先に自分のステージを1つ外してください。",
        cat_err_key="このランチャーにはそのステージの鍵がないため、変更できません。鍵をなくした場合は、Discordで削除を依頼してください。",
        cat_err_not_found="そのステージはもうカタログにありません。",
        cat_err_bad_layout="カタログがそのステージを受け付けませんでした。", cat_err_other="カタログに拒否されました（{err}）。",
        cat_badge_own="カタログに公開中", cat_badge_got="カタログから入手",
        cat_published_on="公開日：{date}", cat_updated_on="更新日：{date}", cat_downloads="ダウンロード数：{n}",
        cat_edited_hint="あなたのコピーには独自の変更があるため、このステージの更新は届きません。",
        cat_broken="このステージはあなたのゲームでは動きません。"),
    "ko": dict(
        stage_tab_create="만들기", stage_tab_browse="둘러보기",
        cat_search_ph="이름 또는 제작자로 검색",
        cat_sort_new="최신순", cat_sort_popular="다운로드순", cat_count="스테이지 수: {n}",
        cat_by="제작자: {author}", cat_based_on="{author}의 {name} 기반",
        cat_get="받기", cat_have="내 목록에 있음", cat_update="업데이트", cat_edited="내 사본이 수정됨",
        cat_yours="내 스테이지", cat_open="제작기에서 열기", cat_remove="카탈로그에서 내리기",
        cat_remove_q="{name}을(를) 카탈로그에서 내릴까요? 이미 받은 사람과 나의 사본은 그대로 남습니다.",
        cat_removed="카탈로그에서 내렸습니다.",
        cat_publish="공개", cat_publish_q="{name}을(를) 카탈로그에 공개할까요? 누구나 둘러보기에서 찾아 사본을 받을 수 있게 됩니다.",
        cat_published="공개했습니다. 이제 누구나 둘러보기에서 찾을 수 있습니다.", cat_updated="업데이트를 공개했습니다.",
        cat_got="{name}이(가) 내 스테이지에 추가되었습니다.", cat_got_update="{name}을(를) 최신으로 업데이트했습니다.",
        cat_empty="아직 스테이지가 없습니다. 첫 번째가 되어 보세요: 만들기에서 내 스테이지를 열고 공개를 누르세요.",
        cat_none_found="검색 결과가 없습니다.", cat_loading="카탈로그를 불러오는 중…", cat_more="더 보기",
        cat_save_first="먼저 변경 사항을 저장한 뒤 공개하세요.", cat_fix_first="공개하기 전에 빨간색으로 표시된 문제를 고치세요.",
        cat_no_server="지금은 이를 가진 커뮤니티 서버가 없습니다",
        cat_err_unreachable="스테이지 카탈로그에 연결하지 못했습니다({err}). 나중에 다시 시도하세요.",
        cat_err_duplicate="그 스테이지는 이미 카탈로그에 있습니다: {author}의 {name}. 내 버전을 공개하려면 무언가를 바꾸세요.",
        cat_err_removed="이 스테이지는 카탈로그에서 내려져 다시 공개할 수 없습니다.",
        cat_err_too_many="카탈로그에는 스테이지를 {n}개까지 둘 수 있습니다. 먼저 내 스테이지 하나를 내리세요.",
        cat_err_key="이 런처에는 그 스테이지의 키가 없어 수정할 수 없습니다. 키를 잃어버렸다면 Discord에서 삭제를 요청하세요.",
        cat_err_not_found="그 스테이지는 더 이상 카탈로그에 없습니다.",
        cat_err_bad_layout="카탈로그가 그 스테이지를 받아들이지 않았습니다.", cat_err_other="카탈로그가 거부했습니다({err}).",
        cat_badge_own="카탈로그에 공개됨", cat_badge_got="카탈로그에서 받음",
        cat_published_on="공개일: {date}", cat_updated_on="업데이트: {date}", cat_downloads="다운로드: {n}",
        cat_edited_hint="내 사본에 자체 변경 사항이 있어 이 스테이지의 업데이트를 받지 않습니다.",
        cat_broken="이 스테이지는 내 게임에서 작동하지 않습니다."),
    "zh-CN": dict(
        stage_tab_create="创建", stage_tab_browse="浏览",
        cat_search_ph="按名称或作者搜索",
        cat_sort_new="最新", cat_sort_popular="下载最多", cat_count="场景数：{n}",
        cat_by="作者：{author}", cat_based_on="基于 {author} 的 {name}",
        cat_get="获取", cat_have="已在你的列表中", cat_update="更新", cat_edited="你的副本已修改",
        cat_yours="你的", cat_open="在编辑器中打开", cat_remove="从目录中移除",
        cat_remove_q="要将 {name} 从目录中移除吗？已经获取的玩家和你都会保留各自的副本。",
        cat_removed="已从目录中移除。",
        cat_publish="发布", cat_publish_q="要将 {name} 发布到目录吗？所有人都能在“浏览”中找到并获取副本。",
        cat_published="已发布。现在所有人都能在“浏览”中找到它。", cat_updated="更新已发布。",
        cat_got="{name} 已加入你的场景。", cat_got_update="{name} 已是最新。",
        cat_empty="还没有场景。来当第一个吧：在“创建”中打开你的场景并点击“发布”。",
        cat_none_found="没有符合搜索的结果。", cat_loading="正在加载目录…", cat_more="加载更多",
        cat_save_first="请先保存更改，再发布。", cat_fix_first="发布前请先修复标红的问题。",
        cat_no_server="目前没有社区服务器提供它",
        cat_err_unreachable="无法连接场景目录（{err}）。请稍后再试。",
        cat_err_duplicate="该场景已在目录中：{author} 的 {name}。修改一些内容即可发布你自己的版本。",
        cat_err_removed="该场景已从目录中移除，无法再次发布。",
        cat_err_too_many="你在目录中最多可以有 {n} 个场景。请先移除一个。",
        cat_err_key="此启动器没有该场景的密钥，因此无法修改。如果你丢失了密钥，请在 Discord 上请求移除它。",
        cat_err_not_found="该场景已不在目录中。",
        cat_err_bad_layout="目录未接受该场景。", cat_err_other="目录拒绝了请求（{err}）。",
        cat_badge_own="已发布到目录", cat_badge_got="来自目录",
        cat_published_on="发布于 {date}", cat_updated_on="更新于 {date}", cat_downloads="下载次数：{n}",
        cat_edited_hint="你的副本有自己的修改，因此不会收到此场景的更新。",
        cat_broken="此场景无法在你的游戏中使用。"),
    "zh-TW": dict(
        stage_tab_create="建立", stage_tab_browse="瀏覽",
        cat_search_ph="依名稱或作者搜尋",
        cat_sort_new="最新", cat_sort_popular="下載最多", cat_count="場景數：{n}",
        cat_by="作者：{author}", cat_based_on="以 {author} 的 {name} 為基礎",
        cat_get="取得", cat_have="已在你的列表中", cat_update="更新", cat_edited="你的副本已修改",
        cat_yours="你的", cat_open="在編輯器中開啟", cat_remove="從目錄中移除",
        cat_remove_q="要將 {name} 從目錄中移除嗎？已經取得的玩家和你都會保留各自的副本。",
        cat_removed="已從目錄中移除。",
        cat_publish="發布", cat_publish_q="要將 {name} 發布到目錄嗎？所有人都能在「瀏覽」中找到並取得副本。",
        cat_published="已發布。現在所有人都能在「瀏覽」中找到它。", cat_updated="更新已發布。",
        cat_got="{name} 已加入你的場景。", cat_got_update="{name} 已是最新。",
        cat_empty="還沒有場景。來當第一個吧：在「建立」中開啟你的場景並按下「發布」。",
        cat_none_found="沒有符合搜尋的結果。", cat_loading="正在載入目錄…", cat_more="載入更多",
        cat_save_first="請先儲存變更，再發布。", cat_fix_first="發布前請先修正標紅的問題。",
        cat_no_server="目前沒有社群伺服器提供它",
        cat_err_unreachable="無法連線到場景目錄（{err}）。請稍後再試。",
        cat_err_duplicate="該場景已在目錄中：{author} 的 {name}。修改一些內容即可發布你自己的版本。",
        cat_err_removed="該場景已從目錄中移除，無法再次發布。",
        cat_err_too_many="你在目錄中最多可以有 {n} 個場景。請先移除一個。",
        cat_err_key="此啟動器沒有該場景的金鑰，因此無法修改。如果你遺失了金鑰，請在 Discord 上請求移除它。",
        cat_err_not_found="該場景已不在目錄中。",
        cat_err_bad_layout="目錄未接受該場景。", cat_err_other="目錄拒絕了請求（{err}）。",
        cat_badge_own="已發布到目錄", cat_badge_got="來自目錄",
        cat_published_on="發布於 {date}", cat_updated_on="更新於 {date}", cat_downloads="下載次數：{n}",
        cat_edited_hint="你的副本有自己的修改，因此不會收到此場景的更新。",
        cat_broken="此場景無法在你的遊戲中使用。"),
}
for _l, _d in _CATALOG.items():
    S[_l].update(_d)

# --- the footer: the Game menu (change the game's executable, restore the original game) and the Scenarios button ---
_FOOTER = {"en": ("Game", "Scenarios"), "es": ("Juego", "Escenarios"), "fr": ("Jeu", "Scénarios"), "it": ("Gioco", "Scenari"),
           "de": ("Spiel", "Szenarien"), "pt": ("Jogo", "Cenários"), "ru": ("Игра", "Сценарии"), "ja": ("ゲーム", "ステージ"),
           "ko": ("게임", "스테이지"), "zh-CN": ("游戏", "场景"), "zh-TW": ("遊戲", "場景")}
for _l, (_g, _s) in _FOOTER.items():
    S[_l].update(game_btn=_g, scenarios_btn=_s)

# --- the Scenario Creator's Clear button (empties the grid; Undo brings it back) ---
for _l, _c in {"en": "Clear", "es": "Vaciar", "fr": "Tout effacer", "it": "Svuota", "de": "Leeren", "pt": "Limpar",
               "ru": "Очистить", "ja": "クリア", "ko": "비우기", "zh-CN": "清空", "zh-TW": "清空"}.items():
    S[_l].update(stage_clear=_c)

# --- Scenario Creator: description, Save as copy, several rooms at once ---
_CREATOR2 = {
    "en": dict(stage_desc_ph="Description (optional): a line or two about it, shown in Browse", stage_copy="Save as copy",
               stage_copy_name="{name} (copy)", stage_copied="Saved as “{name}”. The original stays as it was.",),
    "es": dict(stage_desc_ph="Descripción (opcional): una o dos líneas sobre él, se ve en Explorar", stage_copy="Guardar copia",
               stage_copy_name="{name} (copia)", stage_copied="Guardado como «{name}». El original sigue como estaba.",),
    "fr": dict(stage_desc_ph="Description (facultative) : une ou deux lignes, visibles dans Parcourir", stage_copy="Enregistrer une copie",
               stage_copy_name="{name} (copie)", stage_copied="Enregistré sous « {name} ». L'original reste tel quel.",),
    "it": dict(stage_desc_ph="Descrizione (facoltativa): una o due righe, visibili in Sfoglia", stage_copy="Salva una copia",
               stage_copy_name="{name} (copia)", stage_copied="Salvato come «{name}». L'originale resta com'era.",),
    "de": dict(stage_desc_ph="Beschreibung (optional): ein, zwei Zeilen, in „Durchsuchen“ zu sehen", stage_copy="Als Kopie speichern",
               stage_copy_name="{name} (Kopie)", stage_copied="Als „{name}“ gespeichert. Das Original bleibt unverändert.",),
    "pt": dict(stage_desc_ph="Descrição (opcional): uma ou duas linhas, aparece em Explorar", stage_copy="Salvar cópia",
               stage_copy_name="{name} (cópia)", stage_copied="Salvo como \"{name}\". O original continua como estava.",),
    "ru": dict(stage_desc_ph="Описание (необязательно): пара строк, видно в «Обзоре»", stage_copy="Сохранить копию",
               stage_copy_name="{name} (копия)", stage_copied="Сохранено как «{name}». Оригинал не изменился.",),
    "ja": dict(stage_desc_ph="説明（任意）：1〜2行で。「さがす」に表示されます", stage_copy="コピーを保存",
               stage_copy_name="{name}（コピー）", stage_copied="「{name}」として保存しました。元のステージはそのままです。",),
    "ko": dict(stage_desc_ph="설명(선택): 한두 줄, 둘러보기에 표시됩니다", stage_copy="사본 저장",
               stage_copy_name="{name} (사본)", stage_copied="'{name}'(으)로 저장했습니다. 원본은 그대로입니다.",),
    "zh-CN": dict(stage_desc_ph="简介（可选）：一两行，会显示在“浏览”中", stage_copy="另存副本",
                  stage_copy_name="{name}（副本）", stage_copied="已另存为“{name}”。原场景保持不变。",),
    "zh-TW": dict(stage_desc_ph="簡介（選填）：一兩行，會顯示在「瀏覽」中", stage_copy="另存副本",
                  stage_copy_name="{name}（副本）", stage_copied="已另存為「{name}」。原場景保持不變。",),
}
for _l, _d in _CREATOR2.items():
    S[_l].update(_d)

# --- the Scenario Creator: arrow keys, copy and paste ---
_CREATOR3 = {
    "en": ("Copied {n} room(s). Ctrl+V pastes them.", "There's no free space on the grid to paste them."),
    "es": ("{n} habitación(es) copiada(s). Ctrl+V las pega.", "No queda sitio libre en la cuadrícula para pegarlas."),
    "fr": ("{n} pièce(s) copiée(s). Ctrl+V les colle.", "Il n'y a plus de place libre sur la grille pour les coller."),
    "it": ("{n} stanza/e copiata/e. Ctrl+V le incolla.", "Non c'è spazio libero sulla griglia per incollarle."),
    "de": ("{n} {n:Raum|Räume} kopiert. Strg+V fügt sie ein.", "Auf dem Raster ist kein Platz frei, um sie einzufügen."),
    "pt": ("{n} sala(s) copiada(s). Ctrl+V cola.", "Não há espaço livre na grade para colá-las."),
    "ru": ("Скопировано комнат: {n}. Ctrl+V — вставить.", "На сетке нет свободного места, чтобы их вставить."),
    "ja": ("{n}部屋をコピーしました。Ctrl+Vで貼り付けます。", "グリッドに貼り付ける空きがありません。"),
    "ko": ("방 {n}개를 복사했습니다. Ctrl+V로 붙여 넣으세요.", "그리드에 붙여 넣을 빈 자리가 없습니다."),
    "zh-CN": ("已复制 {n} 个房间。按 Ctrl+V 粘贴。", "网格上没有空位可以粘贴。"),
    "zh-TW": ("已複製 {n} 個房間。按 Ctrl+V 貼上。", "格線上沒有空位可以貼上。"),
}
for _l, (_cp, _np) in _CREATOR3.items():
    S[_l].update(stage_copied_rooms=_cp, stage_no_room_paste=_np)

# --- the Scenario Creator: its limits ---
_LIMITS = {
    'en': ('{n} {n:starting area|starting areas}', 'A scenario can have at most {max} rooms.', 'A scenario can have at most {max} gas leaks.', 'A scenario can have at most {max} starting areas.'),
    'es': ('{n} {n:área de salida|áreas de salida}', 'Un escenario puede tener como mucho {max} habitaciones.', 'Un escenario puede tener como mucho {max} escapes de gas.', 'Un escenario puede tener como mucho {max} áreas de salida.'),
    'fr': ('{n} {n:zone de départ|zones de départ}', 'Un scénario peut avoir au plus {max} pièces.', 'Un scénario peut avoir au plus {max} fuites de gaz.', 'Un scénario peut avoir au plus {max} zones de départ.'),
    'it': ('{n} {n:area iniziale|aree iniziali}', 'Uno scenario può avere al massimo {max} stanze.', 'Uno scenario può avere al massimo {max} fughe di gas.', 'Uno scenario può avere al massimo {max} aree iniziali.'),
    'de': ('{n} {n:Startbereich|Startbereiche}', 'Ein Szenario kann höchstens {max} Räume haben.', 'Ein Szenario kann höchstens {max} Gaslecks haben.', 'Ein Szenario kann höchstens {max} Startbereiche haben.'),
    'pt': ('{n} {n:área inicial|áreas iniciais}', 'Um cenário pode ter no máximo {max} salas.', 'Um cenário pode ter no máximo {max} vazamentos de gás.', 'Um cenário pode ter no máximo {max} áreas iniciais.'),
    'ru': ('стартовых областей: {n}', 'В сценарии может быть не больше {max} комнат.', 'В сценарии может быть не больше {max} утечек газа.', 'В сценарии может быть не больше {max} стартовых областей.'),
    'ja': ('スタートエリア {n}', '1つのステージに置ける部屋は最大{max}個です。', '1つのステージに置けるガス漏れは最大{max}か所です。', '1つのステージに置けるスタートエリアは最大{max}個です。'),
    'ko': ('시작 칸 {n}', '스테이지에는 방을 최대 {max}개까지 둘 수 있습니다.', '스테이지에는 가스 누출을 최대 {max}개까지 둘 수 있습니다.', '스테이지에는 시작 칸을 최대 {max}개까지 둘 수 있습니다.'),
    'zh-CN': ('{n} 个起始区域', '一个场景最多只能有 {max} 个房间。', '一个场景最多只能有 {max} 个燃气泄漏点。', '一个场景最多只能有 {max} 个起始区域。'),
    'zh-TW': ('{n} 個起始區塊', '一個場景最多只能有 {max} 個房間。', '一個場景最多只能有 {max} 個瓦斯外洩點。', '一個場景最多只能有 {max} 個起始區塊。'),
}
_HELP_TITLES = {'en': 'Colours', 'es': 'Colores', 'fr': 'Couleurs', 'it': 'Colori', 'de': 'Farben', 'pt': 'Cores', 'ru': 'Цвета', 'ja': '色', 'ko': '색', 'zh-CN': '颜色', 'zh-TW': '顏色'}
for _l, _c in _HELP_TITLES.items():
    S[_l].update(stage_help_colours=_c)
for _l, (_sp, _r, _g, _s) in _LIMITS.items():
    S[_l].update(stage_spawns_n=_sp, stage_full_rooms=_r, stage_full_gas=_g, stage_full_spawns=_s)

# --- the Scenario Creator: cut, and the unsaved changes dot ---
for _l, (_c, _d) in {'en': ('Cut {n} room(s). Ctrl+V puts them back.', 'Unsaved changes'), 'es': ('{n} habitación(es) cortada(s). Ctrl+V las vuelve a poner.', 'Cambios sin guardar'), 'fr': ('{n} pièce(s) coupée(s). Ctrl+V les remet.', 'Modifications non enregistrées'), 'it': ('{n} stanza/e tagliata/e. Ctrl+V le rimette.', 'Modifiche non salvate'), 'de': ('{n} {n:Raum|Räume} ausgeschnitten. Strg+V fügt sie wieder ein.', 'Ungespeicherte Änderungen'), 'pt': ('{n} sala(s) recortada(s). Ctrl+V as coloca de volta.', 'Alterações não salvas'), 'ru': ('Вырезано комнат: {n}. Ctrl+V — вставить обратно.', 'Есть несохранённые изменения'), 'ja': ('{n}部屋を切り取りました。Ctrl+Vで戻せます。', '未保存の変更があります'), 'ko': ('방 {n}개를 잘라냈습니다. Ctrl+V로 다시 놓을 수 있습니다.', '저장하지 않은 변경 사항'), 'zh-CN': ('已剪切 {n} 个房间。按 Ctrl+V 放回。', '有未保存的更改'), 'zh-TW': ('已剪下 {n} 個房間。按 Ctrl+V 放回。', '有未儲存的變更')}.items():
    S[_l].update(stage_cut_rooms=_c, stage_unsaved_dot=_d)

# --- the Scenario Creator opens empty ---
for _l, (_p, _o) in {'en': ('Choose an original…', 'Open one of your scenarios, or choose an original at the top, first.'), 'es': ('Elige un original…', 'Primero abre uno de tus escenarios o elige un original arriba.'), 'fr': ('Choisir un original…', "Ouvrez d'abord un de vos scénarios, ou choisissez un original en haut."), 'it': ('Scegli un originale…', 'Prima apri uno dei tuoi scenari o scegli un originale in alto.'), 'de': ('Original wählen …', 'Öffne zuerst eines deiner Szenarien oder wähle oben ein Original.'), 'pt': ('Escolha um original…', 'Primeiro abra um dos seus cenários ou escolha um original no topo.'), 'ru': ('Выберите оригинал…', 'Сначала откройте один из своих сценариев или выберите оригинал вверху.'), 'ja': ('元のステージを選ぶ…', '先に自分のステージを開くか、上で元のステージを選んでください。'), 'ko': ('원본 선택…', '먼저 내 스테이지를 열거나 위에서 원본을 선택하세요.'), 'zh-CN': ('选择原版场景…', '请先打开你的一个场景，或在上方选择一个原版场景。'), 'zh-TW': ('選擇原版場景…', '請先開啟你的一個場景，或在上方選擇一個原版場景。')}.items():
    S[_l].update(stage_pick_original=_p, stage_open_first=_o)

# --- the catalog: no unchanged originals ---
for _l, _m in {'en': 'This is the same as {name}. Change something before publishing it.', 'es': 'Es igual que {name}. Cambia algo antes de publicarlo.', 'fr': "C'est la même chose que {name}. Modifiez quelque chose avant de le publier.", 'it': 'È uguale a {name}. Cambia qualcosa prima di pubblicarlo.', 'de': 'Das ist dasselbe wie {name}. Ändere etwas, bevor du es veröffentlichst.', 'pt': 'É igual a {name}. Mude alguma coisa antes de publicar.', 'ru': 'Это то же самое, что {name}. Измените что-нибудь перед публикацией.', 'ja': 'これは「{name}」と同じです。公開する前に何か変更してください。', 'ko': '{name}와(과) 같습니다. 게시하기 전에 무언가를 바꾸세요.', 'zh-CN': '这与“{name}”相同。请先做些修改再发布。', 'zh-TW': '這與「{name}」相同。請先做些修改再發布。'}.items():
    S[_l].update(cat_same_as_original=_m)

# --- the Scenario Creator: the "?" over the map ---
for _l, _h in {'en': 'How to use it', 'es': 'Cómo se usa', 'fr': "Mode d'emploi", 'it': 'Come si usa', 'de': "So funktioniert's", 'pt': 'Como usar', 'ru': 'Как пользоваться', 'ja': '使い方', 'ko': '사용법', 'zh-CN': '使用方法', 'zh-TW': '使用方法'}.items():
    S[_l].update(stage_help_btn=_h)

# --- the Scenario Creator: how to use it (the "?" over the map): sections, "title\nkey<TAB>what\n..." ---
_HOWTO = {'en': 'Rooms\nDrag\tMove a room\nClick\tSelect it\nShift+click\tAdd it to the selection\nDrag from an empty spot\tSelect every room in the box\nR\tTurn the selection (nothing selected: the whole scenario)\nArrow keys\tMove the selection one square\nDel\tRemove the selection\n\nStarting areas\nDrag from “Starting area”\tAdd one\nDrag\tMove it\nDrag off the rooms\tRemove it\n\nRight-click\nA door\tDoor → furniture → secret passage\nA window\tLet the wild dogs in\nElsewhere in a room\tAdd or remove a gas leak\n\nKeys\nCtrl+Z · Ctrl+Y\tUndo · redo\nCtrl+C · Ctrl+V\tCopy · paste (even into another scenario)\nCtrl+X\tCut\nCtrl+D\tDuplicate', 'es': 'Habitaciones\nArrastrar\tMover una habitación\nClic\tElegirla\nMayús+clic\tAñadirla a la selección\nArrastrar desde un hueco vacío\tElegir todas las del recuadro\nR\tGirar la selección (sin selección: todo el escenario)\nFlechas\tMover la selección una casilla\nSupr\tQuitar la selección\n\nÁreas de salida\nArrastrar desde «Área de salida»\tAñadir una\nArrastrar\tMoverla\nSacarla de las habitaciones\tQuitarla\n\nClic derecho\nEn una puerta\tPuerta → muebles → pasadizo\nEn una ventana\tQue entren perros salvajes\nEn otro sitio de una habitación\tPoner o quitar un escape de gas\n\nTeclas\nCtrl+Z · Ctrl+Y\tDeshacer · rehacer\nCtrl+C · Ctrl+V\tCopiar · pegar (también en otro escenario)\nCtrl+X\tCortar\nCtrl+D\tDuplicar', 'fr': "Pièces\nGlisser\tDéplacer une pièce\nClic\tLa choisir\nMaj+clic\tL'ajouter à la sélection\nGlisser depuis un endroit vide\tChoisir toutes celles du cadre\nR\tTourner la sélection (sans sélection : tout le scénario)\nFlèches\tDéplacer la sélection d'une case\nSuppr\tRetirer la sélection\n\nZones de départ\nGlisser depuis « Zone de départ »\tEn ajouter une\nGlisser\tLa déplacer\nLa sortir des pièces\tLa retirer\n\nClic droit\nSur une porte\tPorte → meubles → passage secret\nSur une fenêtre\tFaire entrer les chiens sauvages\nAilleurs dans une pièce\tAjouter ou retirer une fuite de gaz\n\nTouches\nCtrl+Z · Ctrl+Y\tAnnuler · rétablir\nCtrl+C · Ctrl+V\tCopier · coller (même dans un autre scénario)\nCtrl+X\tCouper\nCtrl+D\tDupliquer", 'it': 'Stanze\nTrascinare\tSpostare una stanza\nClic\tSceglierla\nMaiusc+clic\tAggiungerla alla selezione\nTrascinare da un punto vuoto\tScegliere tutte quelle nel riquadro\nR\tRuotare la selezione (senza selezione: tutto lo scenario)\nFrecce\tSpostare la selezione di una casella\nCanc\tTogliere la selezione\n\nAree iniziali\nTrascinare da «Area iniziale»\tAggiungerne una\nTrascinare\tSpostarla\nPortarla fuori dalle stanze\tToglierla\n\nClic destro\nSu una porta\tPorta → mobili → passaggio segreto\nSu una finestra\tFar entrare i cani selvatici\nAltrove in una stanza\tMettere o togliere una fuga di gas\n\nTasti\nCtrl+Z · Ctrl+Y\tAnnulla · ripeti\nCtrl+C · Ctrl+V\tCopia · incolla (anche in un altro scenario)\nCtrl+X\tTaglia\nCtrl+D\tDuplica', 'de': 'Räume\nZiehen\tEinen Raum verschieben\nKlick\tIhn auswählen\nUmschalt+Klick\tZur Auswahl hinzufügen\nVon einer leeren Stelle ziehen\tAlle Räume im Rahmen auswählen\nR\tAuswahl drehen (ohne Auswahl: das ganze Szenario)\nPfeiltasten\tAuswahl um ein Feld verschieben\nEntf\tAuswahl entfernen\n\nStartbereiche\nAus „Startbereich“ ziehen\tEinen hinzufügen\nZiehen\tIhn verschieben\nAus den Räumen ziehen\tIhn entfernen\n\nRechtsklick\nAuf eine Tür\tTür → Möbel → Geheimgang\nAuf ein Fenster\tWilde Hunde hereinlassen\nSonst in einem Raum\tGasleck setzen oder entfernen\n\nTasten\nStrg+Z · Strg+Y\tRückgängig · wiederholen\nStrg+C · Strg+V\tKopieren · einfügen (auch in ein anderes Szenario)\nStrg+X\tAusschneiden\nStrg+D\tDuplizieren', 'pt': 'Salas\nArrastar\tMover uma sala\nClique\tEscolhê-la\nShift+clique\tJuntá-la à seleção\nArrastar de um espaço vazio\tEscolher todas as da caixa\nR\tGirar a seleção (sem seleção: o cenário inteiro)\nSetas\tMover a seleção uma casa\nDel\tRemover a seleção\n\nÁreas iniciais\nArrastar de “Área inicial”\tAdicionar uma\nArrastar\tMovê-la\nArrastar para fora das salas\tRemovê-la\n\nBotão direito\nNuma porta\tPorta → móveis → passagem secreta\nNuma janela\tDeixar os cães selvagens entrarem\nNoutro lugar de uma sala\tPôr ou tirar um vazamento de gás\n\nTeclas\nCtrl+Z · Ctrl+Y\tDesfazer · refazer\nCtrl+C · Ctrl+V\tCopiar · colar (até em outro cenário)\nCtrl+X\tRecortar\nCtrl+D\tDuplicar', 'ru': 'Комнаты\nПеретащить\tПереместить комнату\nКлик\tВыбрать её\nShift+клик\tДобавить к выделению\nТянуть с пустого места\tВыбрать все комнаты в рамке\nR\tПовернуть выделение (без выделения — весь сценарий)\nСтрелки\tСдвинуть выделение на клетку\nDel\tУбрать выделение\n\nСтартовые области\nТянуть из «Стартовая область»\tДобавить\nПеретащить\tПереместить\nВынести за пределы комнат\tУбрать\n\nПравый клик\nПо двери\tДверь → мебель → тайный ход\nПо окну\tВпустить диких собак\nВ другом месте комнаты\tПоставить или убрать утечку газа\n\nКлавиши\nCtrl+Z · Ctrl+Y\tОтменить · повторить\nCtrl+C · Ctrl+V\tКопировать · вставить (даже в другой сценарий)\nCtrl+X\tВырезать\nCtrl+D\tДублировать', 'ja': '部屋\nドラッグ\t部屋を移動\nクリック\t選択\nShift+クリック\t選択に追加\n空いた所からドラッグ\t枠内の部屋をすべて選択\nR\t選択を回転（未選択ならステージ全体）\n矢印キー\t選択を1マス移動\nDelete\t選択を削除\n\nスタートエリア\n「スタートエリア」からドラッグ\t追加\nドラッグ\t移動\n部屋の外へドラッグ\t削除\n\n右クリック\nドア\tドア → 家具 → 隠し通路\n窓\t野犬の侵入口にする\n部屋のその他の場所\tガス漏れを置く・消す\n\nキー\nCtrl+Z · Ctrl+Y\t元に戻す · やり直す\nCtrl+C · Ctrl+V\tコピー · 貼り付け（別のステージにも）\nCtrl+X\t切り取り\nCtrl+D\t複製', 'ko': "방\n끌기\t방 옮기기\n클릭\t고르기\nShift+클릭\t선택에 추가\n빈 곳에서 끌기\t상자 안의 방 모두 고르기\nR\t선택 회전 (선택 없음: 스테이지 전체)\n화살표 키\t선택을 한 칸 옮기기\nDel\t선택 제거\n\n시작 칸\n'시작 칸'에서 끌기\t추가\n끌기\t옮기기\n방 밖으로 끌기\t제거\n\n오른쪽 클릭\n문\t문 → 가구 → 비밀 통로\n창문\t들개 침입구\n방의 다른 곳\t가스 누출 놓기·지우기\n\n키\nCtrl+Z · Ctrl+Y\t실행 취소 · 다시 실행\nCtrl+C · Ctrl+V\t복사 · 붙여넣기 (다른 스테이지에도)\nCtrl+X\t잘라내기\nCtrl+D\t복제", 'zh-CN': '房间\n拖动\t移动房间\n点击\t选中\nShift+点击\t加入选择\n从空白处拖动\t选中方框内的所有房间\nR\t旋转所选（未选择时：整个场景）\n方向键\t将所选移动一格\nDel\t移除所选\n\n起始区域\n从“起始区域”拖入\t添加\n拖动\t移动\n拖到房间外\t移除\n\n右键\n门\t门 → 家具 → 密道\n窗户\t设为野狗入口\n房间其他地方\t添加或移除燃气泄漏点\n\n按键\nCtrl+Z · Ctrl+Y\t撤销 · 重做\nCtrl+C · Ctrl+V\t复制 · 粘贴（也能粘贴到其他场景）\nCtrl+X\t剪切\nCtrl+D\t复制一份', 'zh-TW': '房間\n拖曳\t移動房間\n點擊\t選取\nShift+點擊\t加入選取\n從空白處拖曳\t選取方框內的所有房間\nR\t旋轉所選（未選取時：整個場景）\n方向鍵\t將所選移動一格\nDel\t移除所選\n\n起始區塊\n從「起始區塊」拖入\t新增\n拖曳\t移動\n拖到房間外\t移除\n\n右鍵\n門\t門 → 家具 → 密道\n窗戶\t設為野狗入口\n房間其他地方\t新增或移除瓦斯外洩點\n\n按鍵\nCtrl+Z · Ctrl+Y\t復原 · 重做\nCtrl+C · Ctrl+V\t複製 · 貼上（也能貼到其他場景）\nCtrl+X\t剪下\nCtrl+D\t再製一份'}
for _l, _h in _HOWTO.items():
    S[_l].update(stage_howto=_h)

# --- the Scenario Creator's 3D preview ---
for _l, _h in {"en": "Drag to turn · wheel to zoom · double-click to reset", "es": "Arrastra para girar · rueda para acercar · doble clic para volver",
               "fr": "Glissez pour tourner · molette pour zoomer · double-clic pour revenir", "it": "Trascina per ruotare · rotella per lo zoom · doppio clic per tornare",
               "de": "Ziehen zum Drehen · Mausrad zum Zoomen · Doppelklick zum Zurücksetzen", "pt": "Arraste para girar · roda para zoom · clique duplo para voltar",
               "ru": "Тяните, чтобы вращать · колесо — масштаб · двойной щелчок — сброс", "ja": "ドラッグで回転・ホイールでズーム・ダブルクリックで元に戻す",
               "ko": "드래그로 회전 · 휠로 확대/축소 · 더블클릭으로 초기화", "zh-CN": "拖动旋转 · 滚轮缩放 · 双击复位", "zh-TW": "拖曳旋轉 · 滾輪縮放 · 按兩下復位"}.items():
    S[_l].update(stage_3d_hint=_h)

for _l, _n in {"en": "The 3D preview can't run on this PC (its graphics driver doesn't offer WebGL).",
               "es": "La vista 3D no funciona en este PC (su controlador gráfico no ofrece WebGL).",
               "fr": "L'aperçu 3D ne fonctionne pas sur ce PC (son pilote graphique ne propose pas WebGL).",
               "it": "L'anteprima 3D non funziona su questo PC (il driver grafico non offre WebGL).",
               "de": "Die 3D-Vorschau läuft auf diesem PC nicht (der Grafiktreiber bietet kein WebGL).",
               "pt": "A prévia 3D não funciona neste PC (o driver de vídeo não oferece WebGL).",
               "ru": "3D-просмотр не работает на этом ПК (графический драйвер не поддерживает WebGL).",
               "ja": "このPCでは3Dプレビューを表示できません（グラフィックドライバーがWebGLに対応していません）。",
               "ko": "이 PC에서는 3D 미리보기를 쓸 수 없습니다(그래픽 드라이버가 WebGL을 지원하지 않음).",
               "zh-CN": "此电脑无法显示 3D 预览（显卡驱动不支持 WebGL）。",
               "zh-TW": "此電腦無法顯示 3D 預覽（顯示卡驅動程式不支援 WebGL）。"}.items():
    S[_l].update(stage_3d_none=_n)

# --- your own music (Mods > Music); the phases have the game's own names ---
_MUSIC = {
    "en": dict(music_original="Original", mods_tab_music="Music",
               music_desc="Play your own songs instead of the game's music, or move the game's music around. Each piece repeats until the music changes, and only you hear it. You can change them with the game open.",
               music_yours="Your songs", music_game="Game music",
               music_pick="Choose a file…", music_open="Open music folder",
               music_bad="This song can't be read. Use an mp3, ogg, flac or wav file.",
               music_long="This song is too long: {min} minutes at most.", music_title="Title and menus",
               music_command="Command Phase: {name}", music_action="Action Phase", music_final="Final Turn",
               music_deduction="Final Deduction", music_results="Result", music_credits="Staff Credits"),
    "es": dict(music_original="Original", mods_tab_music="Música",
               music_desc="Pon tus propias canciones en lugar de la música del juego, o cambia de sitio la del juego. Cada una se repite hasta que cambia la música, y solo la oyes tú. Puedes cambiarlas con el juego abierto.",
               music_yours="Tus canciones", music_game="Música del juego",
               music_pick="Elegir un archivo…", music_open="Abrir carpeta de música",
               music_bad="No se puede leer esta canción. Usa un archivo mp3, ogg, flac o wav.",
               music_long="Esta canción es demasiado larga: {min} minutos como máximo.", music_title="Título y menús",
               music_command="Fase de mando: {name}", music_action="Fase de acción", music_final="Último turno",
               music_deduction="Deducción final", music_results="Resultado", music_credits="Títulos de crédito"),
    "fr": dict(music_original="Originale", mods_tab_music="Musique",
               music_desc="Mettez vos propres chansons à la place de la musique du jeu, ou changez de place celle du jeu. Chacune se répète jusqu'à ce que la musique change, et vous seul l'entendez. Vous pouvez les changer pendant que le jeu est ouvert.",
               music_yours="Vos chansons", music_game="Musique du jeu",
               music_pick="Choisir un fichier…", music_open="Ouvrir le dossier de musique",
               music_bad="Impossible de lire cette chanson. Utilisez un fichier mp3, ogg, flac ou wav.",
               music_long="Cette chanson est trop longue : {min} minutes maximum.", music_title="Titre et menus",
               music_command="Phase d'ordre : {name}", music_action="Phase d'action", music_final="Tour final",
               music_deduction="Déduction finale", music_results="Résultat", music_credits="Crédits"),
    "it": dict(music_original="Originale", mods_tab_music="Musica",
               music_desc="Metti le tue canzoni al posto della musica del gioco, o cambia di posto quella del gioco. Ognuna si ripete finché la musica non cambia, e la senti solo tu. Puoi cambiarle con il gioco aperto.",
               music_yours="Le tue canzoni", music_game="Musica del gioco",
               music_pick="Scegli un file…", music_open="Apri cartella della musica",
               music_bad="Impossibile leggere questa canzone. Usa un file mp3, ogg, flac o wav.",
               music_long="Questa canzone è troppo lunga: {min} minuti al massimo.", music_title="Titolo e menu",
               music_command="Fase di comando: {name}", music_action="Fase di azione", music_final="Turno finale",
               music_deduction="Deduzione finale", music_results="Risultato", music_credits="Ringraziamenti"),
    "de": dict(music_original="Original", mods_tab_music="Musik",
               music_desc="Spiele deine eigenen Lieder statt der Musik des Spiels oder verteile die Musik des Spiels neu. Jedes Stück wiederholt sich, bis die Musik wechselt, und nur du hörst es. Du kannst sie bei geöffnetem Spiel ändern.",
               music_yours="Deine Lieder", music_game="Musik des Spiels",
               music_pick="Datei auswählen…", music_open="Musikordner öffnen",
               music_bad="Dieses Lied kann nicht gelesen werden. Verwende eine mp3-, ogg-, flac- oder wav-Datei.",
               music_long="Dieses Lied ist zu lang: höchstens {min} Minuten.", music_title="Titel und Menüs",
               music_command="Befehlsphase: {name}", music_action="Aktionsphase", music_final="Letzte Runde",
               music_deduction="Letzte Schlussfolgerung", music_results="Ergebnis", music_credits="Mitwirkende"),
    "pt": dict(music_original="Original", mods_tab_music="Música",
               music_desc="Coloque suas próprias músicas no lugar das músicas do jogo ou troque as do jogo de lugar. Cada uma se repete até a música mudar, e só você ouve. Você pode trocá-las com o jogo aberto.",
               music_yours="Suas músicas", music_game="Músicas do jogo",
               music_pick="Escolher um arquivo…", music_open="Abrir pasta de música",
               music_bad="Não foi possível ler esta música. Use um arquivo mp3, ogg, flac ou wav.",
               music_long="Esta música é longa demais: no máximo {min} minutos.", music_title="Título e menus",
               music_command="Fase de comando: {name}", music_action="Fase de ação", music_final="Rodada final",
               music_deduction="Dedução final", music_results="Resultado", music_credits="Créditos da equipe"),
    "ru": dict(music_original="Оригинал", mods_tab_music="Музыка",
               music_desc="Ставьте свои песни вместо музыки игры или меняйте местами музыку самой игры. Каждая композиция повторяется, пока музыка не сменится, и слышите её только вы. Их можно менять, не закрывая игру.",
               music_yours="Ваши песни", music_game="Музыка игры",
               music_pick="Выбрать файл…", music_open="Открыть папку с музыкой",
               music_bad="Не удалось прочитать эту песню. Используйте файл mp3, ogg, flac или wav.",
               music_long="Эта песня слишком длинная: не более {min} мин.", music_title="Заставка и меню",
               music_command="Фаза команд: {name}", music_action="Фаза действий", music_final="Последний ход",
               music_deduction="Финальное умозаключение", music_results="Результат", music_credits="Разработчики"),
    "ja": dict(music_original="オリジナル", mods_tab_music="BGM", music_desc="ゲームのBGMを自分の曲や、ゲーム内の別のBGMに変えられます。曲は次のBGMに切り替わるまで繰り返され、自分にだけ聞こえます。ゲームを開いたままでも変更できます。",
               music_yours="自分の曲", music_game="ゲームのBGM",
               music_pick="ファイルを選ぶ…", music_open="BGMフォルダーを開く", music_bad="この曲は読み込めません。mp3、ogg、flac、wavのファイルを使ってください。",
               music_long="この曲は長すぎます（最長{min}分）。", music_title="タイトルとメニュー", music_command="コマンドフェイズ：{name}",
               music_action="アクションフェイズ", music_final="最終ターン", music_deduction="最後の推理", music_results="リザルト",
               music_credits="スタッフクレジット"),
    "ko": dict(music_original="원래 BGM", mods_tab_music="BGM",
               music_desc="게임의 BGM을 내 노래나 게임의 다른 BGM으로 바꿉니다. 곡은 BGM이 바뀔 때까지 반복되며 나에게만 들립니다. 게임을 연 채로 바꿀 수 있습니다.",
               music_yours="내 노래", music_game="게임 BGM", music_pick="파일 선택…",
               music_open="BGM 폴더 열기", music_bad="이 노래를 읽을 수 없습니다. mp3, ogg, flac 또는 wav 파일을 사용하세요.",
               music_long="이 노래는 너무 깁니다(최대 {min}분).", music_title="타이틀과 메뉴", music_command="지시 단계: {name}",
               music_action="행동 단계", music_final="최종 턴", music_deduction="마지막 추리", music_results="결과",
               music_credits="스태프 크레딧"),
    "zh-CN": dict(music_original="原版", mods_tab_music="音乐", music_desc="用你自己的歌曲或游戏里的其他音乐替换游戏的背景音乐。每首会循环播放，直到音乐切换，并且只有你能听到。游戏打开时也可以更换。",
               music_yours="你的歌曲", music_game="游戏音乐",
               music_pick="选择文件…", music_open="打开音乐文件夹", music_bad="无法读取这首歌。请使用 mp3、ogg、flac 或 wav 文件。",
               music_long="这首歌太长了：最多 {min} 分钟。", music_title="标题与菜单", music_command="指令阶段：{name}", music_action="行动阶段",
               music_final="最终回合", music_deduction="最终推理", music_results="结果", music_credits="工作人员&鸣谢"),
    "zh-TW": dict(music_original="原版", mods_tab_music="音樂", music_desc="用你自己的歌曲或遊戲裡的其他音樂取代遊戲的背景音樂。每首會循環播放，直到音樂切換，而且只有你聽得到。遊戲開啟時也可以更換。",
               music_yours="你的歌曲", music_game="遊戲音樂",
               music_pick="選擇檔案…", music_open="開啟音樂資料夾", music_bad="無法讀取這首歌。請使用 mp3、ogg、flac 或 wav 檔案。",
               music_long="這首歌太長了：最多 {min} 分鐘。", music_title="標題與選單", music_command="指令階段：{name}", music_action="動作階段",
               music_final="最終回合", music_deduction="最終推理", music_results="結果", music_credits="工作人員列表"),
}
for _l, _d in _MUSIC.items():
    S[_l].update(_d)
