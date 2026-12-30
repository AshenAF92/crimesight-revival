// CRIMESIGHT Revival - texts of the Revival Guide (see CrimeSightRevivalGuide.cs).
//
// One entry per topic; {PAGE} splits a long topic into pages (turned with the screen's arrows).
// In the texts:
//   {B} {LS} {RS} {Y}: icon of the button of the gamepad in use (Xbox, PlayStation or Switch);
//   {H}...{/H}: highlighted in green.
// One version per game language, in TextManager order: ja, en, fr, it, de, es, pt, ru, ko, zh-CN, zh-TW.
// Every page has a picture, with its short text below (see Pictures).
namespace CrimeSightRevival.Mods
{
    static class GuideText
    {
        // Guide name in each language (same order as the arrays below)
        static readonly string[] Names = { "Revivalガイド", "Revival Guide", "Guide Revival", "Guida Revival", "Revival-Leitfaden", "Guía Revival", "Guia Revival", "Гид Revival", "Revival 가이드", "Revival 指南", "Revival 指南" };
        public static string Title(int lang) => Names[L(lang)];

        /// <summary>Game language (TextManager order) -> array index; anything unknown shows English.</summary>
        static int L(int lang) => lang >= 0 && lang <= 10 ? lang : 1;

        static readonly string[] TitlesEs =
        {
            "Mando",
            "Dificultad de la IA",
            "Irene: dar órdenes a Moriarty",
            "Watson: guiar a Sherlock",
            "Rendirse y salir de una partida",
            "Partidas asíncronas",
            "Repeticiones",
            "Ver partidas",
            "Ajustes de la sala",
            "Mods: stickers, avatares y cursor",
            "Modelos 3D y personajes",
            "Escenarios propios",
        };
        static readonly string[] TitlesEn =
        {
            "Controller",
            "AI difficulty",
            "Irene: giving Moriarty orders",
            "Watson: guiding Sherlock",
            "Forfeiting and leaving a match",
            "Async matches",
            "Replays",
            "Watching matches",
            "Room settings",
            "Mods: stamps, avatars and cursor",
            "3D models and characters",
            "Custom scenarios",
        };

        static readonly string[] PagesEs =
        {
            "Mueve el cursor, haz clic y controla la cámara.\n" +
                "Pulsa {LS} o {RS} para cambiar la velocidad." +
            "{PAGE}Los botones de la partida.\n" +
                "{B} también omite los diálogos." +
            "{PAGE}En la sala, añade o quita jugadores\n" +
                "y cambia la dificultad de la IA." +
            "{PAGE}Los botones de los Ajustes del sistema.",
            "En la sala, el anfitrión puede hacer clic en el\n" +
                "{H}icono de la llave inglesa{/H} junto a una IA para elegir su dificultad." +
            "{PAGE}Haz clic en una dificultad. La descripción muestra cómo juega esa IA.\n" +
                "Cuanto más difícil sea, más puntos ganas al vencer." +
            "{PAGE}Cambia la dificultad de {H}Solo esta IA{/H} o de {H}Todas las IA{/H}.\n" +
                "{H}Dejar el hueco libre{/H} hace sitio a otro jugador.",
            "¿Llevas a Irene y Moriarty es una IA? Dale órdenes con tus stickers.\n" +
                "Pon {H}«¡Aquí tienes a tu asesino!»{/H}\n" +
                "sobre el personaje que quieras que mueva." +
            "{PAGE}Luego pon el indicador {H}«Moverse»{/H} donde quieras que vaya.\n" +
                "Moriarty contesta «Entendido» y lo mueve este turno.\n" +
                "Puedes hacerlo con {H}hasta dos personajes por turno{/H}." +
            "{PAGE}{H}Para matar{/H}, pon el sticker sobre el asesino\n" +
                "y {H}«Moverse»{/H} en la casilla del objetivo.\n" +
                "Si lleva arma y llega este turno, ataca." +
            "{PAGE}Pon {H}«Yo controlaré a…»{/H} sobre un personaje:\n" +
                "Moriarty no lo toca este turno.\n" +
                "Si no le das órdenes, juega solo.",
            "¿Llevas a Watson y Sherlock es una IA? Guíalo con tus stickers.\n" +
                "Pon {H}«Sospecho que es el asesino»{/H} sobre un personaje,\n" +
                "o el indicador {H}«Peligro»{/H}." +
            "{PAGE}Turno tras turno, Sherlock aparta de él a quien esté en su habitación.\n" +
                "Al final, lo acusa." +
            "{PAGE}¿Has cambiado de idea?\n" +
                "Pon {H}«No creo que sea el asesino»{/H} sobre el mismo personaje:\n" +
                "Sherlock deja de sospechar de él.",
            "Para rendirte, abre {H}«Ajustes del sistema»{/H}\n" +
                "durante la fase de mando." +
            "{PAGE}Elige {H}«Penalización»{/H}. Cuenta como derrota.\n" +
                "{H}Con otra persona en tu equipo{/H}, se le pregunta primero:\n" +
                "si no acepta en 20 segundos, la partida sigue." +
            "{PAGE}{H}Si se te cierra el juego o pierdes la conexión{/H}, tu sitio se guarda\n" +
                "15 minutos. Si quedan otras personas, una IA lleva tu papel.\n" +
                "Para volver, pulsa {H}«Reabrir el juego»{/H} en el lanzador\n" +
                "(anfitrión o solo) o vuelve a unirte al anfitrión (invitado)." +
            "{PAGE}En el juego, elige {H}«Volver»{/H}:\n" +
                "la partida se pone al día y recuperas tu papel.\n" +
                "{H}«Abandonar»{/H}, o no volver a tiempo, cuenta como derrota.",
            "En una {H}partida asíncrona{/H}, cada uno manda sus órdenes\n" +
                "cuando tiene tiempo, y la partida le espera.\n" +
                "Marca {H}«Partida asíncrona»{/H} al crear la sala,\n" +
                "en un servidor de la comunidad que lo permita." +
            "{PAGE}Para salir, abre {H}«Ajustes del sistema»{/H} y elige {H}«Salir por ahora»{/H}.\n" +
                "No cuenta como derrota." +
            "{PAGE}Para volver, abre {H}Selección de sala{/H} y pulsa tu partida.\n" +
                "Se pone al día y recuperas tu papel.\n" +
                "{H}«Tu turno»{/H} significa que la partida te espera.\n" +
                "Puedes estar en {H}hasta 5{/H} partidas a la vez." +
            "{PAGE}Tienes {H}3 días por turno{/H}, o tu bando se rinde.\n" +
                "{H}Para rendirte desde la lista{/H}, haz clic derecho en la partida\n" +
                "o pulsa {Y} (si estás solo en tu bando)." +
            "{PAGE}Pulsa {H}«Vincular Discord»{/H} en el panel de Servidor propio\n" +
                "del lanzador. Te avisa cuando es tu turno\n" +
                "y cuando acaba una partida.",
            "Tus {H}10 últimas partidas{/H} se guardan en tu PC.\n" +
                "Ábrelas con {H}«Repeticiones»{/H} en el menú de jugar.\n" +
                "Cada una se ve tal como fue, con sus mods y su escenario." +
            "{PAGE}Pulsa una repetición para {H}verla{/H}, o {H}«Eliminar»{/H} para borrarla." +
            "{PAGE}{H}El candado{/H} la guarda para siempre: no cuenta entre las 10\n" +
                "y no se puede eliminar. Púlsalo otra vez para quitarlo." +
            "{PAGE}Mientras la ves, {H}las flechas{/H} cambian de turno\n" +
                "y {H}«Abandonar»{/H} vuelve." +
            "{PAGE}En el último turno, {H}el botón del cuchillo{/H} muestra cómo acabó todo:\n" +
                "el asesinato, o Sherlock impidiéndolo.",
            "En {H}Selección de sala{/H}, haz clic en una partida con {H}«Ver partida»{/H}.\n" +
                "Una partida pública en curso admite {H}hasta 4 espectadores{/H}.\n" +
                "Las salas privadas y las partidas asíncronas no se pueden ver." +
            "{PAGE}Ves la partida como {H}Sherlock{/H}, pero no puedes jugar.\n" +
                "{H}El icono del ojo{/H} indica cuántos la están viendo." +
            "{PAGE}Para dejar de verla, abre {H}«Ajustes del sistema»{/H} y elige {H}«Salir»{/H}.",
            "Revival añade o cambia {H}estos tres ajustes{/H} de la sala.\n" +
                "Los elige el anfitrión y se aplican a todos." +
            "{PAGE}{H}Límite de tiempo{/H}: ahora de 10 a 999 segundos en cualquier sala.\n" +
                "{H}Máximo de turnos{/H}: de 1 a 99.\n" +
                "Útil en mapas grandes y escenarios propios." +
            "{PAGE}{H}Revelar compañero{/H}: si está activado, cada Sherlock y Watson\n" +
                "ve los iconos de todo el equipo detective en la lista de jugadores.",
            "En el lanzador, abre {H}Mods{/H} y pon tus imágenes en la carpeta de mods.\n" +
                "Los stickers y avatares originales del juego nunca cambian." +
            "{PAGE}Una imagen con varios {H}stickers{/H} se separa en stickers sueltos,\n" +
                "sin fondo.\n" +
                "En {H}«Mensajes»{/H} eliges qué dice cada sticker en la partida." +
            "{PAGE}En el juego, tus stickers están en {H}«Ajustes del sistema»{/H},\n" +
                "dentro de {H}«Ajustes de comunicación»{/H}.\n" +
                "Ponlos en cualquiera de tus cuatro páginas." +
            "{PAGE}Tus {H}avatares{/H} están en el mismo sitio, tras los iconos del juego." +
            "{PAGE}En {H}Mods → «Ajustes»{/H} del lanzador, elige tu propio {H}cursor{/H}.\n" +
                "Solo lo ves tú." +
            "{PAGE}En {H}Mods → «Música»{/H} del lanzador, elige tus propias canciones\n" +
                "u otra música del juego para cada momento.\n" +
                "Solo la oyes tú." +
            "{PAGE}En una sala, todos ven {H}los mods de todos{/H}.\n" +
                "Si te falta alguno, el juego te pregunta antes:\n" +
                "elige {H}«Descargar y unirme»{/H}.\n" +
                "Los cambios en tus mods se ven al salir de ella.",
            "En {H}Mods → «Modelos»{/H} del lanzador, dale a un personaje\n" +
                "otro modelo 3D, del juego o tuyo ({H}.fbx{/H} o {H}.glb{/H}).\n" +
                "Solo cambia su aspecto.\n" +
                "Vale también para {H}Sherlock{/H} y {H}Moriarty{/H}." +
            "{PAGE}{H}«Animaciones»{/H}: cambia el reposo, el andar o el correr\n" +
                "de un personaje por los tuyos." +
            "{PAGE}{H}«Personajes nuevos»{/H}: añade un modelo como personaje nuevo,\n" +
                "con su nombre, imagen y frases.\n" +
                "También puede ser un traidor nuevo." +
            "{PAGE}En la sala, abre {H}«Selección de personajes»{/H}.\n" +
                "El anfitrión marca quién puede salir ({H}al menos 6{/H});\n" +
                "cada partida sortea 6." +
            "{PAGE}En una sala, todos ven {H}los modelos de todos{/H}.\n" +
                "Si dos jugadores cambian el mismo personaje,\n" +
                "cuenta el de quien entró antes.\n" +
                "Puedes ocultar los de los demás en {H}Mods → «Modelos»{/H}.",
            "En el lanzador, pulsa {H}«Escenarios»{/H}.\n" +
                "En {H}«Plantilla»{/H}, elige un escenario del juego como punto de partida,\n" +
                "o abre uno de los tuyos." +
            "{PAGE}Haz {H}clic{/H} en una habitación de la lista para añadirla.\n" +
                "Arrastra las habitaciones para moverlas y pulsa {H}R{/H} para girarlas." +
            "{PAGE}Haz {H}clic derecho{/H} en una puerta, una ventana o una habitación\n" +
                "para poner pasadizos ({H}?{/H}), entradas de perros salvajes ({H}W{/H})\n" +
                "y escapes de gas ({H}G{/H}). Arrastra las áreas de salida ({H}S{/H}) para moverlas." +
            "{PAGE}{H}«Explorar»{/H}: consigue los escenarios que han publicado otros.\n" +
                "Comparte los tuyos con {H}«Publicar»{/H}." +
            "{PAGE}Los escenarios que tengas activados salen en {H}la lista de la sala{/H},\n" +
                "junto con los de todos los que están en ella.",
        };

        static readonly string[] PagesEn =
        {
            "Move the cursor, click, and control the camera.\n" +
                "Press {LS} or {RS} to change the speed." +
            "{PAGE}The buttons for a match.\n" +
                "{B} also skips dialogue." +
            "{PAGE}In the room, add or remove players\n" +
                "and set an AI's difficulty." +
            "{PAGE}The buttons in System Settings.",
            "In the room, the host can click the {H}wrench icon{/H} next to an AI\n" +
                "to choose its difficulty." +
            "{PAGE}Click a difficulty. The description shows how that AI plays.\n" +
                "The harder it is, the more points you get for winning." +
            "{PAGE}Set the difficulty for {H}This AI only{/H} or for {H}All AIs{/H}.\n" +
                "{H}Free the seat{/H} makes room for another player.",
            "Playing Irene with an AI Moriarty? Give him orders with your stamps.\n" +
                "Place {H}\"Here is your villain!\"{/H} on the character you want him to move." +
            "{PAGE}Then place the {H}\"Move\"{/H} ping where they should go.\nMoriarty answers \"Understood\" and moves them this turn.\n" +
                "You can do this with {H}up to two characters per turn{/H}." +
            "{PAGE}{H}To kill{/H}, place the stamp on the villain and {H}\"Move\"{/H} on the target's tile.\n" +
                "If they're armed and can get there this turn, they strike." +
            "{PAGE}Place {H}\"I'll command…\"{/H} on a character:\nMoriarty leaves them alone this turn.\n" +
                "If you give no orders, he plays on his own.",
            "Playing Watson with an AI Sherlock? Guide him with your stamps.\n" +
                "Place {H}\"I suspect they are the villain\"{/H} on a character,\n" +
                "or the {H}\"Danger\"{/H} ping." +
            "{PAGE}Turn after turn, Sherlock moves whoever is in their room away from them.\n" +
                "At the end, he accuses them." +
            "{PAGE}Changed your mind?\n" +
                "Place {H}\"I don't think they are the villain\"{/H} on the same character:\n" +
                "Sherlock stops suspecting them.",
            "To forfeit a match, open {H}\"System Settings\"{/H}\n" +
                "during the Command Phase." +
            "{PAGE}Choose {H}\"Forfeit\"{/H}. It counts as a loss.\n" +
                "{H}With another person on your team{/H}, they're asked first:\n" +
                "if they don't agree within 20 seconds, the match goes on." +
            "{PAGE}{H}If your game closes or you lose your connection{/H}, your seat is kept\n" +
                "for 15 minutes. If others are still playing, an AI covers your role.\n" +
                "To go back, click {H}\"Reopen game\"{/H} in the launcher (host or solo)\n" +
                "or join the host again (guest)." +
            "{PAGE}In the game, choose {H}\"Rejoin\"{/H}:\n" +
                "the match catches up and you take your role back.\n" +
                "{H}\"Abandon\"{/H}, or not back in time, counts as a loss.",
            "In an {H}async match{/H}, everyone sends their commands\n" +
                "when they have time, and the match waits for them.\n" +
                "Tick {H}\"Async match\"{/H} when you create the room,\n" +
                "on a community server that allows it." +
            "{PAGE}To leave, open {H}\"System Settings\"{/H} and choose {H}\"Leave for now\"{/H}.\n" +
                "It isn't a loss." +
            "{PAGE}To come back, open {H}Room Selection{/H} and click your match.\n" +
                "It catches up and you take your role back.\n" +
                "{H}\"Your turn\"{/H} means the match is waiting for you.\n" +
                "You can be in {H}up to 5{/H} matches at once." +
            "{PAGE}You have {H}3 days per turn{/H}, or your side forfeits.\n" +
                "{H}To forfeit from the list{/H}, right-click the match, or press {Y}\n" +
                "(when you're alone on your side)." +
            "{PAGE}Click {H}\"Link Discord\"{/H} in the launcher's Custom server panel.\n" +
                "It pings you when it's your turn and when a match ends.",
            "Your {H}last 10 matches{/H} are saved on your PC.\n" +
                "Open them with {H}\"Replays\"{/H} in the Play menu.\n" +
                "Each one is shown as it was played, with its mods and scenario." +
            "{PAGE}Click a replay to {H}watch it{/H}, or {H}\"Delete\"{/H} to remove it." +
            "{PAGE}{H}The lock{/H} keeps a replay for good: it doesn't count in the 10\n" +
                "and can't be deleted. Click it again to unlock it." +
            "{PAGE}While watching, {H}the arrows{/H} change the turn\n" +
                "and {H}\"Quit\"{/H} goes back." +
            "{PAGE}On the last turn, {H}the knife button{/H} shows how the match ended:\n" +
                "the murder, or Sherlock stopping it.",
            "In {H}Room Selection{/H}, click a match marked {H}\"Watch\"{/H}.\n" +
                "{H}Up to 4 spectators{/H} can watch a public match in progress.\n" +
                "Private rooms and async matches can't be watched." +
            "{PAGE}You see the match as {H}Sherlock{/H} does, but you can't play.\n" +
                "{H}The eye icon{/H} shows how many are watching." +
            "{PAGE}To stop watching, open {H}\"System Settings\"{/H} and choose {H}\"Leave\"{/H}.",
            "Revival adds or changes {H}these three settings{/H} of the room.\n" +
                "The host picks them, and they apply to everyone." +
            "{PAGE}{H}Time Limit{/H}: now from 10 to 999 seconds in any room.\n" +
                "{H}Max. Turns{/H}: from 1 to 99.\n" +
                "Handy for big maps and custom scenarios." +
            "{PAGE}{H}Reveal Partner{/H}: when it's on, every Sherlock and Watson\n" +
                "sees the whole detective team's icons in the player list.",
            "In the launcher, open {H}Mods{/H} and put your images in the mods folder.\n" +
                "The game's own stamps and avatars are never changed." +
            "{PAGE}An image with several {H}stamps{/H} is split into separate ones,\n" +
                "and its background is removed.\n" +
                "{H}\"Messages\"{/H} sets what each stamp says in the match." +
            "{PAGE}In the game, your stamps are in {H}\"System Settings\"{/H},\n" +
                "under {H}\"Communication Settings\"{/H}.\n" +
                "Put them on any of your four pages." +
            "{PAGE}Your {H}avatars{/H} are in the same place, after the game's icons." +
            "{PAGE}In the launcher's {H}Mods → \"Settings\"{/H}, choose your own {H}cursor{/H}.\n" +
                "Only you see it." +
            "{PAGE}In the launcher's {H}Mods → \"Music\"{/H}, choose your own songs\n" +
                "or other music from the game for each moment.\n" +
                "Only you hear it." +
            "{PAGE}In a room, everyone sees {H}everyone's mods{/H}.\n" +
                "If you're missing any, the game asks first:\n" +
                "choose {H}\"Download and join\"{/H}.\n" +
                "Changes to your mods show once you leave it.",
            "In the launcher's {H}Mods → \"Models\"{/H}, give a character\n" +
                "another 3D model, from the game or your own\n" +
                "({H}.fbx{/H} or {H}.glb{/H}). Only its look changes.\n" +
                "{H}Sherlock{/H} and {H}Moriarty{/H} can have one too." +
            "{PAGE}{H}\"Animations\"{/H}: replace a character's idle, walk or run\n" +
                "with your own." +
            "{PAGE}{H}\"New characters\"{/H}: add a model as a new character,\n" +
                "with its own name, image and lines.\n" +
                "It can also be a new traitor." +
            "{PAGE}In the room, open {H}\"Character Selection\"{/H}.\n" +
                "The host ticks who can appear ({H}at least 6{/H});\n" +
                "each match draws 6 of them." +
            "{PAGE}In a room, everyone sees {H}everyone's models{/H}.\n" +
                "If two players change the same character,\n" +
                "the one who came in first counts.\n" +
                "You can hide other players' models in {H}Mods → \"Models\"{/H}.",
            "In the launcher, press {H}\"Scenarios\"{/H}.\n" +
                "In {H}\"Template\"{/H}, pick one of the game's scenarios to start from,\n" +
                "or open one of yours." +
            "{PAGE}{H}Click{/H} a room in the list to add it.\n" +
                "Drag the rooms to move them, and press {H}R{/H} to rotate them." +
            "{PAGE}{H}Right-click{/H} a door, a window or a room to set\n" +
                "the secret passages ({H}?{/H}), wild dog entrances ({H}W{/H}) and gas leaks ({H}G{/H}).\n" +
                "Drag the starting areas ({H}S{/H}) to move them." +
            "{PAGE}{H}\"Browse\"{/H}: get the scenarios other players published.\n" +
                "Share yours with {H}\"Publish\"{/H}." +
            "{PAGE}The scenarios you have turned on appear in {H}the room's list{/H},\n" +
                "along with those of everyone in the room.",
        };

        static readonly string[] Helps =
        {
            "Revivalで追加された機能の使い方：コントローラー、AI、非同期対戦、MODなど。",
            "How everything Revival adds works: controller, AI, async matches, mods and more.",
            "Comment marche tout ce qu'ajoute Revival : manette, IA, parties asynchrones, mods et plus.",
            "Come funziona tutto ciò che aggiunge Revival: controller, IA, partite asincrone, mod e altro.",
            "So funktioniert alles, was Revival hinzufügt: Controller, KI, asynchrone Spiele, Mods und mehr.",
            "Cómo funciona lo que añade Revival: mando, IA, partidas asíncronas, mods y más.",
            "Como funciona tudo o que o Revival adiciona: controle, IA, partidas assíncronas, mods e mais.",
            "Как работает все, что добавляет Revival: геймпад, ИИ, асинхронные партии, моды и не только.",
            "Revival이 더한 기능의 사용법: 컨트롤러, AI, 비동기 대전, 모드 등.",
            "Revival新增功能的用法：手柄、AI、异步对战、模组等。",
            "Revival新增功能的用法：控制器、AI、非同步對戰、模組等。",
        };
        public static string Help(int lang) => Helps[L(lang)];

        static readonly string[] TitlesJa =
        {
            "コントローラー",
            "AIの難易度",
            "Irene：Moriartyに指示する",
            "Watson：Sherlockを導く",
            "降参と対戦からの退出",
            "非同期対戦",
            "リプレイ",
            "対戦の観戦",
            "ルーム設定",
            "MOD：スタンプ・アバター・カーソル",
            "3Dモデルとキャラクター",
            "オリジナルステージ",
        };

        static readonly string[] PagesJa =
        {
            "カーソルの移動、クリック、カメラの操作。\n" +
                "{LS}や{RS}を押すと速度が変わります。" +
            "{PAGE}対戦で使うボタン。\n" +
                "{B}で会話もスキップできます。" +
            "{PAGE}ルームでは、プレイヤーの追加や削除、\n" +
                "AIの難易度の変更ができます。" +
            "{PAGE}「システム設定」で使うボタン。",
            "ルームでは、オーナーがAIの横の{H}レンチのアイコン{/H}を押すと、\n" +
                "難易度を選べます。" +
            "{PAGE}難易度をクリックします。説明文でそのAIの特徴がわかります。\n" +
                "難しいほど、勝利時のポイントが増えます。" +
            "{PAGE}難易度は{H}このAIだけ{/H}か{H}すべてのAI{/H}に設定できます。\n" +
                "{H}枠を空ける{/H}で、他のプレイヤーが入れるようになります。",
            "IreneでプレイしていてMoriartyがAIなら、スタンプで指示を出せます。\n" +
                "動かしてほしいキャラに{H}「キラーは任せろ！」{/H}を置きます。" +
            "{PAGE}次に、行かせたい場所に{H}「移動」{/H}Pingを置きます。\n" +
                "Moriartyは「了解」と答え、このターンそのキャラを動かします。\n" +
                "{H}1ターンに2キャラまで{/H}指示できます。" +
            "{PAGE}{H}殺害するには{/H}、キラーにスタンプを、\n" +
                "ターゲットのマスに{H}「移動」{/H}を置きます。\n" +
                "武器を持っていてこのターンにたどり着ければ襲います。" +
            "{PAGE}キャラに{H}「〜を制御します」{/H}を置くと、\n" +
                "Moriartyはこのターンそのキャラを動かしません。\n" +
                "指示を出さなければ、自分で動きます。",
            "WatsonでプレイしていてSherlockがAIなら、スタンプで導けます。\n" +
                "キャラに{H}「キラーだと疑っています」{/H}か、\n" +
                "{H}「危険」{/H}Pingを置きます。" +
            "{PAGE}Sherlockは毎ターン、同じ部屋の人をそのキャラから離します。\n" +
                "最後にそのキャラを指名します。" +
            "{PAGE}考えが変わったら、\n" +
                "同じキャラに{H}「キラーではないと言っています」{/H}を置きます。\n" +
                "Sherlockは疑うのをやめます。",
            "降参するには、コマンドフェイズ中に\n" +
                "{H}「システム設定」{/H}を開きます。" +
            "{PAGE}{H}「降参」{/H}を選びます。敗北になります。\n" +
                "{H}チームに他の人がいる場合{/H}は、先にその人に確認します。\n" +
                "20秒以内に同意がなければ対戦は続きます。" +
            "{PAGE}{H}ゲームが閉じたり接続が切れたりした場合{/H}、席は15分間残ります。\n" +
                "他の人がプレイしていれば、AIがあなたの役を務めます。\n" +
                "戻るには、ランチャーで{H}「ゲームを再度開く」{/H}を押すか\n" +
                "（オーナー・ソロ）、もう一度オーナーに参加します（ゲスト）。" +
            "{PAGE}ゲームで{H}「復帰する」{/H}を選びます。\n" +
                "対戦が追いつき、あなたの役に戻ります。\n" +
                "{H}「放棄する」{/H}か、時間内に戻らなければ敗北になります。",
            "{H}非同期対戦{/H}では、各自が空いた時間にコマンドを送り、\n" +
                "対戦はそれを待ちます。\n" +
                "対応しているコミュニティサーバーで、\n" +
                "ルーム作成時に{H}「非同期対戦」{/H}にチェックします。" +
            "{PAGE}抜けるには、{H}「システム設定」{/H}を開き、\n" +
                "{H}「いったん抜ける」{/H}を選びます。\n" +
                "敗北にはなりません。" +
            "{PAGE}戻るには、{H}ルーム選択{/H}で自分の対戦をクリックします。\n" +
                "対戦が追いつき、あなたの役に戻ります。\n" +
                "{H}「あなたの番」{/H}は、対戦があなたを待っている印です。\n" +
                "{H}同時に5つまで{/H}参加できます。" +
            "{PAGE}{H}1ターンにつき3日{/H}です。過ぎるとその側の降参になります。\n" +
                "{H}一覧から降参するには{/H}、対戦を右クリックするか{Y}を押します\n" +
                "（自分の側にあなたしかいない場合）。" +
            "{PAGE}ランチャーの独自サーバー欄で\n" +
                "{H}「Discordを連携」{/H}をクリックします。\n" +
                "あなたの番のときと対戦が終わったときに通知します。",
            "{H}最新10件の対戦{/H}がPCに保存されます。\n" +
                "プレイメニューの{H}「リプレイ」{/H}から開けます。\n" +
                "MODやステージも、対戦のときのまま表示されます。" +
            "{PAGE}リプレイをクリックすると{H}再生{/H}、\n" +
                "{H}「削除」{/H}で消せます。" +
            "{PAGE}{H}鍵{/H}をかけるとずっと保存されます。10件には数えず、\n" +
                "削除もできません。もう一度押すと解除します。" +
            "{PAGE}再生中は{H}矢印{/H}でターンを切り替え、\n" +
                "{H}「終了」{/H}で戻ります。" +
            "{PAGE}最後のターンでは{H}ナイフのボタン{/H}で対戦の結末を見られます。\n" +
                "殺害か、Sherlockによる阻止です。",
            "{H}ルーム選択{/H}で{H}「観戦」{/H}と出ている対戦をクリックします。\n" +
                "進行中の公開対戦を{H}4人まで{/H}観戦できます。\n" +
                "非公開のルームと非同期対戦は観戦できません。" +
            "{PAGE}{H}Sherlock{/H}の視点で見られますが、プレイはできません。\n" +
                "{H}目のアイコン{/H}は観戦している人数です。" +
            "{PAGE}観戦をやめるには、{H}「システム設定」{/H}を開き、\n" +
                "{H}「退出する」{/H}を選びます。",
            "Revivalでは、ルームの{H}この3つの設定{/H}が\n" +
                "追加または変更されています。\n" +
                "オーナーが決め、全員に適用されます。" +
            "{PAGE}{H}制限時間{/H}：どのルームでも10〜999秒になりました。\n" +
                "{H}最大ターン数{/H}：1〜99。\n" +
                "広いマップやオリジナルステージに便利です。" +
            "{PAGE}{H}パートナーを表示{/H}：オンにすると、\n" +
                "すべてのSherlockとWatsonがプレイヤー一覧で\n" +
                "探偵チーム全員のアイコンを見られます。",
            "ランチャーで{H}MOD{/H}を開き、画像をMODフォルダーに入れます。\n" +
                "ゲーム本来のスタンプやアバターは変わりません。" +
            "{PAGE}複数の{H}スタンプ{/H}が並んだ画像は、\n" +
                "背景を消して1つずつに分けられます。\n" +
                "{H}「メッセージ」{/H}で、対戦中に表示される言葉を決められます。" +
            "{PAGE}ゲームでは、{H}「システム設定」{/H}の\n" +
                "{H}「コミュニケーション設定」{/H}にスタンプがあります。\n" +
                "4つのページのどこにでも入れられます。" +
            "{PAGE}{H}アバター{/H}も同じ場所の、ゲームのアイコンの後にあります。" +
            "{PAGE}ランチャーの{H}MOD→「設定」{/H}で、\n" +
                "自分の{H}カーソル{/H}を選べます。見えるのはあなただけです。" +
            "{PAGE}ランチャーの{H}MOD→「BGM」{/H}で、\n" +
                "自分の曲やゲームの別のBGMを場面ごとに選べます。\n" +
                "聞こえるのはあなただけです。" +
            "{PAGE}ルームでは、{H}全員のMOD{/H}が全員に表示されます。\n" +
                "持っていないMODがあると、先にゲームが確認します。\n" +
                "{H}「ダウンロードして参加」{/H}を選んでください。\n" +
                "MODの変更は、ルームを出ると反映されます。",
            "ランチャーの{H}MOD→「モデル」{/H}で、キャラに別の3Dモデルを付けます。\n" +
                "ゲームのものでも自作（{H}.fbx{/H}か{H}.glb{/H}）でも使えます。\n" +
                "見た目だけが変わります。\n" +
                "{H}Sherlock{/H}と{H}Moriarty{/H}も変えられます。" +
            "{PAGE}{H}「アニメーション」{/H}：キャラの待機・歩き・走りを\n" +
                "自分のものに変えます。" +
            "{PAGE}{H}「新キャラクター」{/H}：名前・画像・セリフを持つ\n" +
                "新しいキャラとしてモデルを加えます。\n" +
                "新しいトレイターにもできます。" +
            "{PAGE}ルームで{H}「キャラクター選択」{/H}を開きます。\n" +
                "オーナーが登場できるキャラにチェックを入れ（{H}6人以上{/H}）、\n" +
                "対戦ごとに6人が選ばれます。" +
            "{PAGE}ルームでは、{H}全員のモデル{/H}が全員に表示されます。\n" +
                "同じキャラを2人が変えている場合は、\n" +
                "先に入った人のものになります。\n" +
                "他の人のモデルは{H}MOD→「モデル」{/H}で非表示にできます。",
            "ランチャーで{H}「ステージ」{/H}を押します。\n" +
                "{H}「テンプレート」{/H}で元にするゲームのステージを選ぶか、\n" +
                "自分のステージを開きます。" +
            "{PAGE}一覧の部屋を{H}クリック{/H}すると追加できます。\n" +
                "部屋はドラッグで移動、{H}R{/H}キーで回転できます。" +
            "{PAGE}ドア・窓・部屋を{H}右クリック{/H}すると、\n" +
                "隠し通路（{H}?{/H}）、野犬の侵入口（{H}W{/H}）、ガス漏れ（{H}G{/H}）を設定できます。\n" +
                "スタートエリア（{H}S{/H}）はドラッグで移動します。" +
            "{PAGE}{H}「さがす」{/H}：ほかのプレイヤーが公開したステージを入手できます。\n" +
                "自分のステージは{H}「公開」{/H}で共有できます。" +
            "{PAGE}オンにしたステージは{H}ルームのステージ一覧{/H}に表示されます。\n" +
                "ルームにいる全員のステージも一覧に入ります。",
        };

        static readonly string[] TitlesFr =
        {
            "Manette",
            "Difficulté de l'IA",
            "Irene : donner des ordres à Moriarty",
            "Watson : guider Sherlock",
            "Abandonner et quitter une partie",
            "Parties asynchrones",
            "Replays",
            "Regarder des parties",
            "Paramètres du salon",
            "Mods : stickers, avatars et curseur",
            "Modèles 3D et personnages",
            "Scénarios perso",
        };

        static readonly string[] PagesFr =
        {
            "Déplacez le curseur, cliquez et contrôlez la caméra.\n" +
                "Appuyez sur {LS} ou {RS} pour changer la vitesse." +
            "{PAGE}Les boutons pendant une partie.\n" +
                "{B} passe aussi les dialogues." +
            "{PAGE}Dans le salon, ajoutez ou retirez des joueurs\n" +
                "et réglez la difficulté de l'IA." +
            "{PAGE}Les boutons dans la Configuration.",
            "Dans le salon, l'hôte peut cliquer sur l'{H}icône de clé à molette{/H}\n" +
                "à côté d'une IA pour choisir sa difficulté." +
            "{PAGE}Cliquez sur une difficulté. La description montre comment joue l'IA.\n" +
                "Plus elle est difficile, plus une victoire rapporte de points." +
            "{PAGE}Réglez la difficulté pour {H}Cette IA seulement{/H} ou {H}Toutes les IA{/H}.\n" +
                "{H}Libérer la place{/H} laisse entrer un autre joueur.",
            "Vous jouez Irene avec un Moriarty IA ?\n" +
                "Donnez-lui des ordres avec vos stickers.\n" +
                "Placez {H}\"Je contrôle l'assassin !\"{/H} sur le personnage à déplacer." +
            "{PAGE}Placez ensuite le marquage {H}\"Déplacement\"{/H} là où il doit aller.\n" +
                "Moriarty répond \"Compris\" et le déplace ce tour-ci.\n" +
                "{H}Deux personnages par tour au maximum{/H}." +
            "{PAGE}{H}Pour tuer{/H}, placez le sticker sur l'assassin\n" +
                "et {H}\"Déplacement\"{/H} sur la case de la cible.\n" +
                "S'il est armé et l'atteint ce tour-ci, il attaque." +
            "{PAGE}Placez {H}\"Je vais contrôler…\"{/H} sur un personnage :\n" +
                "Moriarty n'y touche pas ce tour-ci.\n" +
                "Sans ordres, il joue seul.",
            "Vous jouez Watson avec un Sherlock IA ? Guidez-le avec vos stickers.\n" +
                "Placez {H}\"Je pense que c'est l'assassin.\"{/H} sur un personnage,\n" +
                "ou le marquage {H}\"Danger\"{/H}." +
            "{PAGE}Tour après tour, Sherlock éloigne de lui tous ceux de sa pièce.\n" +
                "À la fin, il l'accuse." +
            "{PAGE}Vous avez changé d'avis ?\n" +
                "Placez {H}\"Je ne pense pas que ce soit l'assassin.\"{/H} sur ce personnage :\n" +
                "Sherlock cesse de le soupçonner.",
            "Pour abandonner une partie, ouvrez {H}\"Configuration\"{/H}\n" +
                "pendant la phase d'ordre." +
            "{PAGE}Choisissez {H}\"Abandonner\"{/H}. Cela compte comme une défaite.\n" +
                "{H}Avec une autre personne dans votre équipe{/H}, on lui demande d'abord :\n" +
                "sans son accord en 20 secondes, la partie continue." +
            "{PAGE}{H}Si votre jeu se ferme ou si vous perdez la connexion{/H}, votre place\n" +
                "est gardée 15 minutes. S'il reste des joueurs, une IA tient votre rôle.\n" +
                "Pour revenir, cliquez sur {H}\"Rouvrir le jeu\"{/H} dans le lanceur\n" +
                "(hôte ou seul) ou rejoignez de nouveau l'hôte (invité)." +
            "{PAGE}Dans le jeu, choisissez {H}\"Rejoindre\"{/H} :\n" +
                "la partie se rattrape et vous reprenez votre rôle.\n" +
                "{H}\"Abandonner\"{/H}, ou pas de retour à temps : c'est une défaite.",
            "Dans une {H}partie asynchrone{/H}, chacun envoie ses ordres\n" +
                "quand il a le temps, et la partie l'attend.\n" +
                "Cochez {H}\"Partie asynchrone\"{/H} en créant le salon,\n" +
                "sur un serveur communautaire qui l'autorise." +
            "{PAGE}Pour partir, ouvrez {H}\"Configuration\"{/H} et choisissez\n" +
                "{H}\"Partir pour l'instant\"{/H}.\n" +
                "Ce n'est pas une défaite." +
            "{PAGE}Pour revenir, ouvrez le {H}choix du salon{/H} et cliquez sur votre partie.\n" +
                "Elle se rattrape et vous reprenez votre rôle.\n" +
                "{H}\"À vous de jouer\"{/H} signifie que la partie vous attend.\n" +
                "Vous pouvez avoir {H}jusqu'à 5{/H} parties à la fois." +
            "{PAGE}Vous avez {H}3 jours par tour{/H}, sinon votre camp abandonne.\n" +
                "{H}Pour abandonner depuis la liste{/H}, faites un clic droit sur la partie\n" +
                "ou appuyez sur {Y} (si vous êtes seul dans votre camp)." +
            "{PAGE}Cliquez sur {H}\"Lier Discord\"{/H} dans le panneau Serveur privé\n" +
                "du lanceur. Il vous prévient quand c'est à vous\n" +
                "et quand une partie se termine.",
            "Vos {H}10 dernières parties{/H} sont enregistrées sur votre PC.\n" +
                "Ouvrez-les avec {H}\"Replays\"{/H} dans le menu de jeu.\n" +
                "Chacune est montrée telle quelle, avec ses mods et son scénario." +
            "{PAGE}Cliquez sur un replay pour {H}le regarder{/H},\n" +
                "ou sur {H}\"Supprimer\"{/H} pour l'effacer." +
            "{PAGE}{H}Le cadenas{/H} garde un replay pour de bon : il ne compte pas\n" +
                "dans les 10 et ne peut pas être supprimé.\n" +
                "Cliquez à nouveau pour le déverrouiller." +
            "{PAGE}Pendant le replay, {H}les flèches{/H} changent de tour\n" +
                "et {H}\"Quitter\"{/H} revient." +
            "{PAGE}Au dernier tour, {H}le bouton couteau{/H} montre la fin de la partie :\n" +
                "le meurtre, ou Sherlock qui l'empêche.",
            "Dans le {H}choix du salon{/H}, cliquez sur une partie marquée {H}\"Regarder\"{/H}.\n" +
                "{H}Jusqu'à 4 spectateurs{/H} par partie publique en cours.\n" +
                "Les salons privés et les parties asynchrones ne se regardent pas." +
            "{PAGE}Vous voyez la partie comme {H}Sherlock{/H}, mais vous ne pouvez pas jouer.\n" +
                "{H}L'icône de l'œil{/H} indique combien de personnes regardent." +
            "{PAGE}Pour arrêter, ouvrez {H}\"Configuration\"{/H} et choisissez {H}\"Quitter\"{/H}.",
            "Revival ajoute ou modifie {H}ces trois paramètres{/H} du salon.\n" +
                "L'hôte les choisit, et ils s'appliquent à tous." +
            "{PAGE}{H}Limite de temps{/H} : désormais de 10 à 999 secondes partout.\n" +
                "{H}Tours max{/H} : de 1 à 99.\n" +
                "Pratique pour les grandes cartes et les scénarios perso." +
            "{PAGE}{H}Révéler le partenaire{/H} : s'il est activé, chaque Sherlock\n" +
                "et Watson voit les icônes de toute l'équipe des détectives\n" +
                "dans la liste des joueurs.",
            "Dans le lanceur, ouvrez {H}Mods{/H} et mettez vos images\n" +
                "dans le dossier des mods. Les stickers et avatars d'origine du jeu\n" +
                "ne changent jamais." +
            "{PAGE}Une image avec plusieurs {H}stickers{/H} est découpée en stickers séparés,\n" +
                "sans fond.\n" +
                "{H}\"Messages\"{/H} définit ce que dit chaque sticker en partie." +
            "{PAGE}Dans le jeu, vos stickers sont dans {H}\"Configuration\"{/H},\n" +
                "sous {H}\"Paramètres communication\"{/H}.\n" +
                "Placez-les sur l'une de vos quatre pages." +
            "{PAGE}Vos {H}avatars{/H} sont au même endroit, après les icônes du jeu." +
            "{PAGE}Dans {H}Mods → \"Paramètres\"{/H} du lanceur, choisissez votre {H}curseur{/H}.\n" +
                "Vous seul le voyez." +
            "{PAGE}Dans {H}Mods → \"Musique\"{/H} du lanceur, choisissez vos chansons\n" +
                "ou d'autres musiques du jeu pour chaque moment.\n" +
                "Vous seul les entendez." +
            "{PAGE}Dans un salon, tout le monde voit {H}les mods de tous{/H}.\n" +
                "S'il vous en manque, le jeu vous le demande d'abord :\n" +
                "choisissez {H}\"Télécharger et rejoindre\"{/H}.\n" +
                "Les changements de vos mods apparaissent quand vous le quittez.",
            "Dans {H}Mods → \"Modèles\"{/H} du lanceur, donnez à un personnage\n" +
                "un autre modèle 3D, du jeu ou le vôtre ({H}.fbx{/H} ou {H}.glb{/H}).\n" +
                "Seule son apparence change.\n" +
                "Cela vaut aussi pour {H}Sherlock{/H} et {H}Moriarty{/H}." +
            "{PAGE}{H}\"Animations\"{/H} : remplacez l'attente, la marche ou la course\n" +
                "d'un personnage par les vôtres." +
            "{PAGE}{H}\"Nouveaux personnages\"{/H} : ajoutez un modèle comme nouveau\n" +
                "personnage, avec son nom, son image et ses répliques.\n" +
                "Il peut aussi être un nouveau traître." +
            "{PAGE}Dans le salon, ouvrez {H}\"Sélection des personnages\"{/H}.\n" +
                "L'hôte coche ceux qui peuvent apparaître ({H}au moins 6{/H}) ;\n" +
                "chaque partie en tire 6." +
            "{PAGE}Dans un salon, tout le monde voit {H}les modèles de tous{/H}.\n" +
                "Si deux joueurs changent le même personnage,\n" +
                "celui arrivé en premier l'emporte.\n" +
                "Vous pouvez masquer ceux des autres dans {H}Mods → \"Modèles\"{/H}.",
            "Dans le lanceur, appuyez sur {H}\"Scénarios\"{/H}.\n" +
                "Dans {H}\"Modèle\"{/H}, choisissez un scénario du jeu comme point de départ,\n" +
                "ou ouvrez l'un des vôtres." +
            "{PAGE}{H}Cliquez{/H} sur une pièce de la liste pour l'ajouter.\n" +
                "Faites glisser les pièces pour les déplacer, {H}R{/H} pour les tourner." +
            "{PAGE}Faites un {H}clic droit{/H} sur une porte, une fenêtre ou une pièce :\n" +
                "passages secrets ({H}?{/H}), entrées des chiens sauvages ({H}W{/H}),\n" +
                "fuites de gaz ({H}G{/H}). Faites glisser les zones de départ ({H}S{/H})." +
            "{PAGE}{H}\"Parcourir\"{/H} : obtenez les scénarios publiés par les autres joueurs.\n" +
                "Partagez les vôtres avec {H}\"Publier\"{/H}." +
            "{PAGE}Vos scénarios activés apparaissent dans {H}la liste du salon{/H},\n" +
                "avec ceux de tous les joueurs présents.",
        };

        static readonly string[] TitlesIt =
        {
            "Controller",
            "Difficoltà dell'IA",
            "Irene: dare ordini a Moriarty",
            "Watson: guidare Sherlock",
            "Forfait e uscita da una partita",
            "Partite asincrone",
            "Replay",
            "Guardare le partite",
            "Impostazioni della stanza",
            "Mod: sticker, avatar e cursore",
            "Modelli 3D e personaggi",
            "Scenari personalizzati",
        };

        static readonly string[] PagesIt =
        {
            "Muovi il cursore, fai clic e controlla la telecamera.\n" +
                "Premi {LS} o {RS} per cambiare la velocità." +
            "{PAGE}I tasti durante una partita.\n" +
                "{B} salta anche i dialoghi." +
            "{PAGE}Nella stanza, aggiungi o togli giocatori\n" +
                "e cambia la difficoltà dell'IA." +
            "{PAGE}I tasti nelle Impostazioni sistema.",
            "Nella stanza, l'host può premere l'{H}icona della chiave inglese{/H}\n" +
                "accanto a un'IA per sceglierne la difficoltà." +
            "{PAGE}Premi una difficoltà. La descrizione mostra come gioca quell'IA.\n" +
                "Più è difficile, più punti ottieni vincendo." +
            "{PAGE}Imposta la difficoltà per {H}Solo questa IA{/H} o per {H}Tutte le IA{/H}.\n" +
                "{H}Libera il posto{/H} fa spazio a un altro giocatore.",
            "Giochi con Irene e Moriarty è un'IA? Dagli ordini con i tuoi sticker.\n" +
                "Metti {H}\"Ecco l'aggressore!\"{/H} sul personaggio che vuoi fargli muovere." +
            "{PAGE}Poi metti il segnale {H}\"Sposta\"{/H} dove vuoi che vada.\n" +
                "Moriarty risponde \"Capito\" e lo muove in questo turno.\n" +
                "{H}Al massimo due personaggi per turno{/H}." +
            "{PAGE}{H}Per uccidere{/H}, metti lo sticker sull'aggressore\n" +
                "e {H}\"Sposta\"{/H} sulla casella del bersaglio.\n" +
                "Se è armato e ci arriva in questo turno, attacca." +
            "{PAGE}Metti {H}\"Io impartirò comandi a…\"{/H} su un personaggio:\n" +
                "Moriarty non lo tocca in questo turno.\n" +
                "Senza ordini, gioca da solo.",
            "Giochi con Watson e Sherlock è un'IA? Guidalo con i tuoi sticker.\n" +
                "Metti {H}\"Sospetto che sia l'aggressore.\"{/H} su un personaggio,\n" +
                "o il segnale {H}\"Pericolo\"{/H}." +
            "{PAGE}Turno dopo turno, Sherlock allontana da lui\n" +
                "chi si trova nella sua stanza.\n" +
                "Alla fine lo accusa." +
            "{PAGE}Hai cambiato idea?\n" +
                "Metti {H}\"Non penso che sia l'aggressore.\"{/H} sullo stesso personaggio:\n" +
                "Sherlock smette di sospettare di lui.",
            "Per dichiarare forfait, apri {H}\"Impostazioni sistema\"{/H}\n" +
                "durante la fase di comando." +
            "{PAGE}Scegli {H}\"Forfait\"{/H}. Conta come sconfitta.\n" +
                "{H}Con un'altra persona nella tua squadra{/H}, prima viene chiesto a lei:\n" +
                "se non accetta entro 20 secondi, la partita continua." +
            "{PAGE}{H}Se il gioco si chiude o perdi la connessione{/H}, il tuo posto resta\n" +
                "tuo per 15 minuti. Se restano altre persone, un'IA copre il tuo ruolo.\n" +
                "Per tornare, premi {H}\"Riapri il gioco\"{/H} nel launcher\n" +
                "(host o da solo) o unisciti di nuovo all'host (ospite)." +
            "{PAGE}Nel gioco, scegli {H}\"Rientra\"{/H}:\n" +
                "la partita si mette in pari e riprendi il tuo ruolo.\n" +
                "{H}\"Abbandona\"{/H}, o non tornare in tempo, conta come sconfitta.",
            "In una {H}partita asincrona{/H}, ognuno invia i suoi comandi\n" +
                "quando ha tempo, e la partita lo aspetta.\n" +
                "Spunta {H}\"Partita asincrona\"{/H} quando crei la stanza,\n" +
                "su un server della community che lo permette." +
            "{PAGE}Per uscire, apri {H}\"Impostazioni sistema\"{/H} e scegli {H}\"Esci per ora\"{/H}.\n" +
                "Non è una sconfitta." +
            "{PAGE}Per tornare, apri {H}Selezione stanza{/H} e clicca sulla tua partita.\n" +
                "Si mette in pari e riprendi il tuo ruolo.\n" +
                "{H}\"Tocca a te\"{/H} significa che la partita ti aspetta.\n" +
                "Puoi avere {H}fino a 5{/H} partite alla volta." +
            "{PAGE}Hai {H}3 giorni per turno{/H}, altrimenti la tua squadra dichiara forfait.\n" +
                "{H}Per il forfait dalla lista{/H}, fai clic destro sulla partita\n" +
                "o premi {Y} (se sei solo nella tua squadra)." +
            "{PAGE}Clicca {H}\"Collega Discord\"{/H} nel pannello Server privato\n" +
                "del launcher. Ti avvisa quando tocca a te\n" +
                "e quando una partita finisce.",
            "Le tue {H}ultime 10 partite{/H} vengono salvate sul tuo PC.\n" +
                "Aprile con {H}\"Replay\"{/H} nel menu di gioco.\n" +
                "Ognuna si vede com'è stata giocata, con i suoi mod e il suo scenario." +
            "{PAGE}Clicca su un replay per {H}guardarlo{/H}, o su {H}\"Elimina\"{/H} per cancellarlo." +
            "{PAGE}{H}Il lucchetto{/H} conserva un replay per sempre: non conta nei 10\n" +
                "e non si può eliminare. Cliccalo di nuovo per sbloccarlo." +
            "{PAGE}Durante il replay, {H}le frecce{/H} cambiano turno\n" +
                "ed {H}\"Esci\"{/H} torna indietro." +
            "{PAGE}All'ultimo turno, {H}il pulsante del coltello{/H} mostra com'è finita:\n" +
                "l'omicidio, o Sherlock che lo impedisce.",
            "In {H}Selezione stanza{/H}, clicca una partita con {H}\"Guarda\"{/H}.\n" +
                "Una partita pubblica in corso ammette {H}fino a 4 spettatori{/H}.\n" +
                "Le stanze private e le partite asincrone non si possono guardare." +
            "{PAGE}Vedi la partita come {H}Sherlock{/H}, ma non puoi giocare.\n" +
                "{H}L'icona dell'occhio{/H} indica quanti stanno guardando." +
            "{PAGE}Per smettere, apri {H}\"Impostazioni sistema\"{/H} e scegli {H}\"Esci\"{/H}.",
            "Revival aggiunge o cambia {H}queste tre impostazioni{/H} della stanza.\n" +
                "Le sceglie l'host e valgono per tutti." +
            "{PAGE}{H}Limite di tempo{/H}: ora da 10 a 999 secondi in qualsiasi stanza.\n" +
                "{H}Numero max turni{/H}: da 1 a 99.\n" +
                "Utile per mappe grandi e scenari personalizzati." +
            "{PAGE}{H}Mostra il partner{/H}: se è attiva, ogni Sherlock e Watson\n" +
                "vede le icone di tutta la squadra dei detective\n" +
                "nell'elenco dei giocatori.",
            "Nel launcher, apri {H}Mod{/H} e metti le immagini nella cartella dei mod.\n" +
                "Gli sticker e gli avatar originali del gioco non cambiano mai." +
            "{PAGE}Un'immagine con più {H}sticker{/H} viene divisa in sticker singoli,\n" +
                "senza sfondo.\n" +
                "In {H}\"Messaggi\"{/H} scegli cosa dice ogni sticker in partita." +
            "{PAGE}Nel gioco, i tuoi sticker sono in {H}\"Impostazioni sistema\"{/H},\n" +
                "sotto {H}\"Impostazioni comunicazione\"{/H}.\n" +
                "Mettili in una delle tue quattro pagine." +
            "{PAGE}I tuoi {H}avatar{/H} sono nello stesso posto, dopo le icone del gioco." +
            "{PAGE}In {H}Mod → \"Impostazioni\"{/H} del launcher, scegli il tuo {H}cursore{/H}.\n" +
                "Lo vedi solo tu." +
            "{PAGE}In {H}Mod → \"Musica\"{/H} del launcher, scegli le tue canzoni\n" +
                "o altra musica del gioco per ogni momento.\n" +
                "La senti solo tu." +
            "{PAGE}In una stanza, tutti vedono {H}i mod di tutti{/H}.\n" +
                "Se te ne manca qualcuno, il gioco te lo chiede prima:\n" +
                "scegli {H}\"Scarica ed entra\"{/H}.\n" +
                "Le modifiche ai tuoi mod si vedono quando ne esci.",
            "In {H}Mod → \"Modelli\"{/H} del launcher, dai a un personaggio\n" +
                "un altro modello 3D, del gioco o tuo ({H}.fbx{/H} o {H}.glb{/H}).\n" +
                "Cambia solo l'aspetto.\n" +
                "Vale anche per {H}Sherlock{/H} e {H}Moriarty{/H}." +
            "{PAGE}{H}\"Animazioni\"{/H}: sostituisci la posa da fermo, la camminata\n" +
                "o la corsa di un personaggio con le tue." +
            "{PAGE}{H}\"Nuovi personaggi\"{/H}: aggiungi un modello come nuovo personaggio,\n" +
                "con nome, immagine e battute sue.\n" +
                "Può anche essere un nuovo traditore." +
            "{PAGE}Nella stanza, apri {H}\"Selezione dei personaggi\"{/H}.\n" +
                "L'host spunta chi può comparire ({H}almeno 6{/H});\n" +
                "ogni partita ne estrae 6." +
            "{PAGE}In una stanza, tutti vedono {H}i modelli di tutti{/H}.\n" +
                "Se due giocatori cambiano lo stesso personaggio,\n" +
                "vale quello di chi è entrato prima.\n" +
                "Puoi nascondere quelli degli altri in {H}Mod → \"Modelli\"{/H}.",
            "Nel launcher, premi {H}\"Scenari\"{/H}.\n" +
                "In {H}\"Modello\"{/H}, scegli uno scenario del gioco da cui partire,\n" +
                "o apri uno dei tuoi." +
            "{PAGE}Fai {H}clic{/H} su una stanza dell'elenco per aggiungerla.\n" +
                "Trascina le stanze per spostarle e premi {H}R{/H} per ruotarle." +
            "{PAGE}Fai {H}clic destro{/H} su una porta, una finestra o una stanza per mettere\n" +
                "passaggi segreti ({H}?{/H}), ingressi dei cani selvatici ({H}W{/H})\n" +
                "e fughe di gas ({H}G{/H}). Trascina le aree iniziali ({H}S{/H}) per spostarle." +
            "{PAGE}{H}\"Sfoglia\"{/H}: ottieni gli scenari pubblicati dagli altri giocatori.\n" +
                "Condividi i tuoi con {H}\"Pubblica\"{/H}." +
            "{PAGE}Gli scenari che hai attivato compaiono {H}nell'elenco della stanza{/H},\n" +
                "insieme a quelli di tutti i presenti.",
        };

        static readonly string[] TitlesDe =
        {
            "Controller",
            "KI-Schwierigkeit",
            "Irene: Moriarty Befehle geben",
            "Watson: Sherlock lenken",
            "Aufgeben und Spiel verlassen",
            "Asynchrone Spiele",
            "Wiederholungen",
            "Spielen zuschauen",
            "Raumeinstellungen",
            "Mods: Sticker, Avatare und Cursor",
            "3D-Modelle und Figuren",
            "Eigene Szenarien",
        };

        static readonly string[] PagesDe =
        {
            "Bewege den Cursor, klicke und steuere die Kamera.\n" +
                "Drücke {LS} oder {RS}, um das Tempo zu ändern." +
            "{PAGE}Die Tasten während eines Spiels.\n" +
                "{B} überspringt auch Dialoge." +
            "{PAGE}Im Raum: Spieler hinzufügen oder entfernen\n" +
                "und die Schwierigkeit der KI ändern." +
            "{PAGE}Die Tasten in den Systemeinstellungen.",
            "Im Raum kann der Host auf das {H}Schraubenschlüssel-Symbol{/H}\n" +
                "neben einer KI klicken, um ihre Schwierigkeit zu wählen." +
            "{PAGE}Klicke auf eine Schwierigkeit. Die Beschreibung zeigt die Spielweise.\n" +
                "Je schwerer sie ist, desto mehr Punkte gibt ein Sieg." +
            "{PAGE}Lege die Schwierigkeit für {H}Nur diese KI{/H} oder {H}Alle KIs{/H} fest.\n" +
                "{H}Platz freigeben{/H} macht Platz für einen anderen Spieler.",
            "Du spielst Irene mit einem KI-Moriarty?\n" +
                "Gib ihm mit deinen Stickern Befehle.\n" +
                "Setze {H}„Das ist der Schurke!“{/H} auf die Figur, die er bewegen soll." +
            "{PAGE}Setze dann den Ping {H}„Bewegen“{/H} dorthin, wohin sie gehen soll.\n" +
                "Moriarty antwortet „Verstanden“ und bewegt sie in dieser Runde.\n" +
                "Das geht mit {H}bis zu zwei Figuren pro Runde{/H}." +
            "{PAGE}{H}Zum Töten{/H} setze den Sticker auf den Schurken\n" +
                "und {H}„Bewegen“{/H} auf das Feld des Ziels.\n" +
                "Ist er bewaffnet und kommt in dieser Runde hin, greift er an." +
            "{PAGE}Setze {H}„Ich kontrolliere …“{/H} auf eine Figur:\n" +
                "Moriarty rührt sie in dieser Runde nicht an.\n" +
                "Ohne Befehle spielt er allein.",
            "Du spielst Watson mit einem KI-Sherlock?\n" +
                "Lenke ihn mit deinen Stickern.\n" +
                "Setze {H}„Ich glaube, dass diese Figur der Schurke ist.“{/H}\n" +
                "oder den Ping {H}„Gefahr“{/H} auf eine Figur." +
            "{PAGE}Runde für Runde bringt Sherlock alle in ihrem Zimmer von ihr weg.\n" +
                "Am Ende beschuldigt er sie." +
            "{PAGE}Meinung geändert? Setze auf dieselbe Figur\n" +
                "{H}„Ich glaube nicht, dass diese Figur der Schurke ist.“{/H}\n" +
                "Sherlock verdächtigt sie dann nicht mehr.",
            "Um aufzugeben, öffne in der Befehlsphase\n" +
                "die {H}„Systemeinstellungen“{/H}." +
            "{PAGE}Wähle {H}„Aufgeben“{/H}. Das zählt als Niederlage.\n" +
                "{H}Mit einer anderen Person im Team{/H} wird sie zuerst gefragt:\n" +
                "Stimmt sie nicht in 20 Sekunden zu, geht das Spiel weiter." +
            "{PAGE}{H}Wenn sich dein Spiel schließt oder die Verbindung abbricht{/H}, bleibt\n" +
                "dein Platz 15 Minuten frei. Spielen noch andere, übernimmt eine KI.\n" +
                "Zum Zurückkehren klickst du im Launcher auf {H}„Spiel erneut öffnen“{/H}\n" +
                "(Host oder allein) oder trittst dem Host wieder bei (Gast)." +
            "{PAGE}Wähle im Spiel {H}„Wieder beitreten“{/H}:\n" +
                "Das Spiel holt auf, und du übernimmst wieder deine Rolle.\n" +
                "{H}„Aufgeben“{/H} oder nicht rechtzeitig zurück: Das ist eine Niederlage.",
            "In einem {H}asynchronen Spiel{/H} schickt jeder seine Befehle,\n" +
                "wenn er Zeit hat, und das Spiel wartet auf ihn.\n" +
                "Hake beim Erstellen des Raums {H}„Asynchrones Spiel“{/H} an,\n" +
                "auf einem Community-Server, der es erlaubt." +
            "{PAGE}Zum Verlassen öffne die {H}„Systemeinstellungen“{/H} und wähle\n" +
                "{H}„Vorerst verlassen“{/H}. Das ist keine Niederlage." +
            "{PAGE}Zum Zurückkehren öffne {H}„Raum wählen“{/H} und klicke auf dein Spiel.\n" +
                "Es holt auf, und du übernimmst wieder deine Rolle.\n" +
                "{H}„Du bist dran“{/H} heißt, dass das Spiel auf dich wartet.\n" +
                "Du kannst {H}bis zu 5{/H} Spiele gleichzeitig haben." +
            "{PAGE}Du hast {H}3 Tage pro Runde{/H}, sonst gibt deine Seite auf.\n" +
                "{H}Zum Aufgeben aus der Liste{/H} klicke rechts auf das Spiel\n" +
                "oder drücke {Y} (wenn du allein auf deiner Seite bist)." +
            "{PAGE}Klicke auf {H}„Discord verknüpfen“{/H} im Bereich Eigener Server\n" +
                "des Launchers.\n" +
                "Er meldet sich, wenn du dran bist und wenn ein Spiel endet.",
            "Deine {H}letzten 10 Spiele{/H} werden auf deinem PC gespeichert.\n" +
                "Öffne sie mit {H}„Wiederholungen“{/H} im Spielmenü.\n" +
                "Jedes wird so gezeigt, wie es war, mit seinen Mods und Szenario." +
            "{PAGE}Klicke auf eine Wiederholung, um sie {H}anzusehen{/H},\n" +
                "oder auf {H}„Löschen“{/H}, um sie zu entfernen." +
            "{PAGE}{H}Das Schloss{/H} behält eine Wiederholung dauerhaft: Sie zählt nicht\n" +
                "zu den 10 und lässt sich nicht löschen.\n" +
                "Erneut klicken gibt sie wieder frei." +
            "{PAGE}Beim Ansehen wechseln {H}die Pfeile{/H} die Runde,\n" +
                "und {H}„Beenden“{/H} geht zurück." +
            "{PAGE}In der letzten Runde zeigt {H}der Messer-Button{/H}, wie das Spiel endete:\n" +
                "der Mord, oder wie Sherlock ihn verhindert.",
            "Klicke unter {H}„Raum wählen“{/H} auf ein Spiel mit {H}„Zuschauen“{/H}.\n" +
                "{H}Bis zu 4 Zuschauer{/H} pro laufendem öffentlichen Spiel.\n" +
                "Privaten Räumen und asynchronen Spielen kann man nicht zuschauen." +
            "{PAGE}Du siehst das Spiel wie {H}Sherlock{/H}, kannst aber nicht spielen.\n" +
                "{H}Das Augensymbol{/H} zeigt, wie viele zuschauen." +
            "{PAGE}Zum Beenden öffne die {H}„Systemeinstellungen“{/H}\n" +
                "und wähle {H}„Verlassen“{/H}.",
            "Revival ergänzt oder ändert {H}diese drei Einstellungen{/H} des Raums.\n" +
                "Der Host legt sie fest, und sie gelten für alle." +
            "{PAGE}{H}Zeitlimit{/H}: jetzt 10 bis 999 Sekunden in jedem Raum.\n" +
                "{H}Max. Runden{/H}: 1 bis 99.\n" +
                "Praktisch für große Karten und eigene Szenarien." +
            "{PAGE}{H}Partner anzeigen{/H}: Ist es an, sieht jeder Sherlock und Watson\n" +
                "in der Spielerliste die Symbole des ganzen Detektiv-Teams.",
            "Öffne im Launcher {H}Mods{/H} und lege deine Bilder in den Mod-Ordner.\n" +
                "Die Original-Sticker und -Avatare des Spiels ändern sich nie." +
            "{PAGE}Ein Bild mit mehreren {H}Stickern{/H} wird in einzelne Sticker\n" +
                "ohne Hintergrund zerlegt.\n" +
                "Unter {H}„Nachrichten“{/H} legst du fest, was jeder Sticker im Spiel sagt." +
            "{PAGE}Im Spiel findest du deine Sticker in {H}„Systemeinstellungen“{/H}\n" +
                "unter {H}„Kommunikationseinstellungen“{/H}.\n" +
                "Lege sie auf eine deiner vier Seiten." +
            "{PAGE}Deine {H}Avatare{/H} sind am selben Ort, nach den Symbolen des Spiels." +
            "{PAGE}Wähle im Launcher unter {H}Mods → „Einstellungen“{/H}\n" +
                "deinen eigenen {H}Cursor{/H}. Nur du siehst ihn." +
            "{PAGE}Wähle im Launcher unter {H}Mods → „Musik“{/H} eigene Lieder\n" +
                "oder andere Musik des Spiels für jeden Moment.\n" +
                "Nur du hörst sie." +
            "{PAGE}In einem Raum sehen alle {H}die Mods von allen{/H}.\n" +
                "Fehlen dir welche, fragt das Spiel zuerst:\n" +
                "Wähle {H}„Herunterladen und beitreten“{/H}.\n" +
                "Änderungen an deinen Mods erscheinen, sobald du ihn verlässt.",
            "Gib im Launcher unter {H}Mods → „Modelle“{/H} einer Figur\n" +
                "ein anderes 3D-Modell, aus dem Spiel oder dein eigenes\n" +
                "({H}.fbx{/H} oder {H}.glb{/H}). Nur das Aussehen ändert sich.\n" +
                "Das geht auch bei {H}Sherlock{/H} und {H}Moriarty{/H}." +
            "{PAGE}{H}„Animationen“{/H}: Ersetze Stehen, Gehen oder Laufen einer Figur\n" +
                "durch deine eigenen." +
            "{PAGE}{H}„Neue Figuren“{/H}: Füge ein Modell als neue Figur hinzu,\n" +
                "mit eigenem Namen, Bild und eigenen Sätzen.\n" +
                "Es kann auch ein neuer Verräter sein." +
            "{PAGE}Öffne im Raum die {H}„Figurenauswahl“{/H}.\n" +
                "Der Host hakt an, wer vorkommen darf ({H}mindestens 6{/H});\n" +
                "jedes Spiel lost 6 davon aus." +
            "{PAGE}In einem Raum sehen alle {H}die Modelle von allen{/H}.\n" +
                "Ändern zwei Spieler dieselbe Figur,\n" +
                "zählt, wer zuerst da war.\n" +
                "Die der anderen kannst du unter {H}Mods → „Modelle“{/H} ausblenden.",
            "Drücke im Launcher auf {H}„Szenarien“{/H}.\n" +
                "Wähle unter {H}„Vorlage“{/H} ein Szenario des Spiels als Ausgangspunkt\n" +
                "oder öffne eines von deinen." +
            "{PAGE}{H}Klicke{/H} auf ein Zimmer in der Liste, um es hinzuzufügen.\n" +
                "Ziehe die Zimmer, um sie zu verschieben, und drehe sie mit {H}R{/H}." +
            "{PAGE}{H}Rechtsklicke{/H} auf eine Tür, ein Fenster oder ein Zimmer für\n" +
                "Geheimgänge ({H}?{/H}), Eingänge für wilde Hunde ({H}W{/H}) und Gaslecks ({H}G{/H}).\n" +
                "Ziehe die Startbereiche ({H}S{/H}), um sie zu verschieben." +
            "{PAGE}{H}„Durchsuchen“{/H}: Hol dir Szenarien anderer Spieler.\n" +
                "Teile deine mit {H}„Veröffentlichen“{/H}." +
            "{PAGE}Deine eingeschalteten Szenarien erscheinen {H}in der Liste des Raums{/H},\n" +
                "zusammen mit denen aller Spieler im Raum.",
        };

        static readonly string[] TitlesPt =
        {
            "Controle",
            "Dificuldade da IA",
            "Irene: dar ordens a Moriarty",
            "Watson: guiar Sherlock",
            "Desistir e sair de uma partida",
            "Partidas assíncronas",
            "Replays",
            "Assistir partidas",
            "Configurações da sala",
            "Mods: emojis, avatares e cursor",
            "Modelos 3D e personagens",
            "Cenários próprios",
        };

        static readonly string[] PagesPt =
        {
            "Mova o cursor, clique e controle a câmera.\n" +
                "Aperte {LS} ou {RS} para mudar a velocidade." +
            "{PAGE}Os botões durante uma partida.\n" +
                "{B} também pula os diálogos." +
            "{PAGE}Na sala, adicione ou remova jogadores\n" +
                "e mude a dificuldade da IA." +
            "{PAGE}Os botões nas Configurações do sistema.",
            "Na sala, o host pode clicar no {H}ícone de chave inglesa{/H}\n" +
                "ao lado de uma IA para escolher a dificuldade." +
            "{PAGE}Clique em uma dificuldade. A descrição mostra como essa IA joga.\n" +
                "Quanto mais difícil, mais pontos você ganha ao vencer." +
            "{PAGE}Defina a dificuldade para {H}Só esta IA{/H} ou {H}Todas as IAs{/H}.\n" +
                "{H}Liberar a vaga{/H} abre espaço para outro jogador.",
            "Joga com Irene e Moriarty é uma IA? Dê ordens a ele com seus emojis.\n" +
                "Coloque {H}\"Aqui está o assassino!\"{/H} no personagem que quer que ele mova." +
            "{PAGE}Depois coloque a marca {H}\"Mover\"{/H} onde quer que ele vá.\n" +
                "Moriarty responde \"Entendido\" e o move nesta rodada.\n" +
                "{H}Até dois personagens por rodada{/H}." +
            "{PAGE}{H}Para matar{/H}, coloque o emoji no assassino\n" +
                "e {H}\"Mover\"{/H} no espaço do alvo.\n" +
                "Se ele estiver armado e chegar lá nesta rodada, ataca." +
            "{PAGE}Coloque {H}\"Vou controlar…\"{/H} em um personagem:\n" +
                "Moriarty não mexe nele nesta rodada.\n" +
                "Sem ordens, ele joga sozinho.",
            "Joga com Watson e Sherlock é uma IA? Guie-o com seus emojis.\n" +
                "Coloque {H}\"Suspeito que seja o assassino.\"{/H} em um personagem,\n" +
                "ou a marca {H}\"Perigo\"{/H}." +
            "{PAGE}Rodada após rodada, Sherlock afasta dele quem estiver no mesmo cômodo.\n" +
                "No final, ele o acusa." +
            "{PAGE}Mudou de ideia?\n" +
                "Coloque {H}\"Não acho que seja o assassino.\"{/H} no mesmo personagem:\n" +
                "Sherlock deixa de suspeitar dele.",
            "Para desistir, abra {H}\"Configurações do sistema\"{/H}\n" +
                "durante a fase de comando." +
            "{PAGE}Escolha {H}\"Desistir\"{/H}. Conta como derrota.\n" +
                "{H}Com outra pessoa na sua equipe{/H}, ela é consultada primeiro:\n" +
                "se não aceitar em 20 segundos, a partida continua." +
            "{PAGE}{H}Se o jogo fechar ou você perder a conexão{/H}, seu lugar fica guardado\n" +
                "por 15 minutos. Se houver outras pessoas, uma IA cobre o seu papel.\n" +
                "Para voltar, clique em {H}\"Reabrir o jogo\"{/H} no launcher\n" +
                "(host ou sozinho) ou entre de novo na sala do host (convidado)." +
            "{PAGE}No jogo, escolha {H}\"Voltar\"{/H}:\n" +
                "a partida se atualiza e você retoma o seu papel.\n" +
                "{H}\"Abandonar\"{/H}, ou não voltar a tempo, conta como derrota.",
            "Em uma {H}partida assíncrona{/H}, cada um envia seus comandos\n" +
                "quando tem tempo, e a partida espera.\n" +
                "Marque {H}\"Partida assíncrona\"{/H} ao criar a sala,\n" +
                "em um servidor da comunidade que permita." +
            "{PAGE}Para sair, abra {H}\"Configurações do sistema\"{/H} e escolha\n" +
                "{H}\"Sair por enquanto\"{/H}.\n" +
                "Não conta como derrota." +
            "{PAGE}Para voltar, abra a {H}Seleção de sala{/H} e clique na sua partida.\n" +
                "Ela se atualiza e você retoma o seu papel.\n" +
                "{H}\"Sua vez\"{/H} significa que a partida espera por você.\n" +
                "Você pode ter {H}até 5{/H} partidas ao mesmo tempo." +
            "{PAGE}Você tem {H}3 dias por rodada{/H}, ou o seu lado desiste.\n" +
                "{H}Para desistir pela lista{/H}, clique com o botão direito na partida\n" +
                "ou aperte {Y} (se você estiver sozinho no seu lado)." +
            "{PAGE}Clique em {H}\"Vincular Discord\"{/H} no painel Servidor próprio\n" +
                "do launcher. Ele avisa quando é sua vez\n" +
                "e quando uma partida termina.",
            "Suas {H}10 últimas partidas{/H} ficam salvas no seu PC.\n" +
                "Abra-as com {H}\"Replays\"{/H} no menu de jogo.\n" +
                "Cada uma aparece como foi jogada, com seus mods e cenário." +
            "{PAGE}Clique em um replay para {H}assistir{/H},\n" +
                "ou em {H}\"Excluir\"{/H} para apagá-lo." +
            "{PAGE}{H}O cadeado{/H} guarda um replay para sempre: não conta entre os 10\n" +
                "e não pode ser excluído. Clique de novo para destrancá-lo." +
            "{PAGE}Durante o replay, {H}as setas{/H} mudam a rodada\n" +
                "e {H}\"Sair\"{/H} volta." +
            "{PAGE}Na última rodada, {H}o botão da faca{/H} mostra como a partida terminou:\n" +
                "o assassinato, ou Sherlock impedindo-o.",
            "Na {H}Seleção de sala{/H}, clique em uma partida com {H}\"Assistir\"{/H}.\n" +
                "Uma partida pública em andamento aceita {H}até 4 espectadores{/H}.\n" +
                "Salas privadas e partidas assíncronas não podem ser assistidas." +
            "{PAGE}Você vê a partida como {H}Sherlock{/H}, mas não pode jogar.\n" +
                "{H}O ícone do olho{/H} mostra quantos estão assistindo." +
            "{PAGE}Para parar, abra {H}\"Configurações do sistema\"{/H} e escolha {H}\"Sair\"{/H}.",
            "O Revival adiciona ou muda {H}estas três configurações{/H} da sala.\n" +
                "O host as define, e elas valem para todos." +
            "{PAGE}{H}Limite de tempo{/H}: agora de 10 a 999 segundos em qualquer sala.\n" +
                "{H}Máximo de rodadas{/H}: de 1 a 99.\n" +
                "Útil em mapas grandes e cenários próprios." +
            "{PAGE}{H}Revelar parceiro{/H}: se estiver ligada, cada Sherlock e Watson\n" +
                "vê os ícones de toda a equipe de detetives na lista de jogadores.",
            "No launcher, abra {H}Mods{/H} e coloque suas imagens na pasta de mods.\n" +
                "Os emojis e avatares originais do jogo nunca mudam." +
            "{PAGE}Uma imagem com vários {H}emojis{/H} é separada em emojis avulsos,\n" +
                "sem fundo.\n" +
                "Em {H}\"Mensagens\"{/H}, você escolhe o que cada emoji diz na partida." +
            "{PAGE}No jogo, seus emojis ficam em {H}\"Configurações do sistema\"{/H},\n" +
                "dentro de {H}\"Configurações de comunicação\"{/H}.\n" +
                "Coloque-os em qualquer uma das suas quatro páginas." +
            "{PAGE}Seus {H}avatares{/H} ficam no mesmo lugar, depois dos ícones do jogo." +
            "{PAGE}Em {H}Mods → \"Configurações\"{/H} do launcher, escolha seu {H}cursor{/H}.\n" +
                "Só você o vê." +
            "{PAGE}Em {H}Mods → \"Música\"{/H} do launcher, escolha suas próprias músicas\n" +
                "ou outras do jogo para cada momento.\n" +
                "Só você as ouve." +
            "{PAGE}Em uma sala, todos veem {H}os mods de todos{/H}.\n" +
                "Se faltar algum para você, o jogo pergunta antes:\n" +
                "escolha {H}\"Baixar e entrar\"{/H}.\n" +
                "As mudanças nos seus mods aparecem quando você sai dela.",
            "Em {H}Mods → \"Modelos\"{/H} do launcher, dê a um personagem\n" +
                "outro modelo 3D, do jogo ou seu ({H}.fbx{/H} ou {H}.glb{/H}).\n" +
                "Só a aparência muda.\n" +
                "Vale também para {H}Sherlock{/H} e {H}Moriarty{/H}." +
            "{PAGE}{H}\"Animações\"{/H}: troque a pose parada, o andar ou a corrida\n" +
                "de um personagem pelos seus." +
            "{PAGE}{H}\"Novos personagens\"{/H}: adicione um modelo como personagem novo,\n" +
                "com nome, imagem e falas próprios.\n" +
                "Também pode ser um novo traidor." +
            "{PAGE}Na sala, abra {H}\"Seleção de personagens\"{/H}.\n" +
                "O host marca quem pode aparecer ({H}pelo menos 6{/H});\n" +
                "cada partida sorteia 6." +
            "{PAGE}Em uma sala, todos veem {H}os modelos de todos{/H}.\n" +
                "Se dois jogadores mudam o mesmo personagem,\n" +
                "vale o de quem entrou primeiro.\n" +
                "Você pode ocultar os dos outros em {H}Mods → \"Modelos\"{/H}.",
            "No launcher, aperte {H}\"Cenários\"{/H}.\n" +
                "Em {H}\"Modelo\"{/H}, escolha um cenário do jogo como ponto de partida,\n" +
                "ou abra um dos seus." +
            "{PAGE}{H}Clique{/H} em um cômodo da lista para adicioná-lo.\n" +
                "Arraste os cômodos para movê-los e aperte {H}R{/H} para girá-los." +
            "{PAGE}{H}Clique com o botão direito{/H} em uma porta, janela ou cômodo para pôr\n" +
                "passagens secretas ({H}?{/H}), entradas dos cães selvagens ({H}W{/H})\n" +
                "e vazamentos de gás ({H}G{/H}). Arraste as áreas iniciais ({H}S{/H})." +
            "{PAGE}{H}\"Explorar\"{/H}: obtenha os cenários que outros jogadores publicaram.\n" +
                "Compartilhe os seus com {H}\"Publicar\"{/H}." +
            "{PAGE}Os cenários que você ativou aparecem {H}na lista da sala{/H},\n" +
                "junto com os de todos que estão nela.",
        };

        static readonly string[] TitlesRu =
        {
            "Геймпад",
            "Сложность ИИ",
            "Irene: приказы для Moriarty",
            "Watson: подсказки для Sherlock",
            "Сдаться и выйти из партии",
            "Асинхронные партии",
            "Повторы",
            "Просмотр партий",
            "Настройки комнаты",
            "Моды: шаблоны, аватары, курсор",
            "3D-модели и персонажи",
            "Свои сценарии",
        };

        static readonly string[] PagesRu =
        {
            "Двигайте курсор, кликайте и управляйте камерой.\n" +
                "Нажмите {LS} или {RS}, чтобы изменить скорость." +
            "{PAGE}Кнопки во время партии.\n" +
                "{B} также пропускает диалоги." +
            "{PAGE}В комнате можно добавлять и убирать игроков\n" +
                "и менять сложность ИИ." +
            "{PAGE}Кнопки в системных настройках.",
            "В комнате организатор может нажать на {H}значок гаечного ключа{/H}\n" +
                "рядом с ИИ, чтобы выбрать его сложность." +
            "{PAGE}Нажмите на сложность. Описание показывает, как играет этот ИИ.\n" +
                "Чем он сложнее, тем больше очков за победу." +
            "{PAGE}Задайте сложность: {H}Только этот ИИ{/H} или {H}Все ИИ{/H}.\n" +
                "{H}Освободить место{/H} — место для другого игрока.",
            "Играете за Irene, а Moriarty — ИИ? Отдавайте ему приказы шаблонами.\n" +
                "Поставьте {H}«вот он, злодей!»{/H}\n" +
                "на персонажа, которого он должен передвинуть." +
            "{PAGE}Затем поставьте сигнал {H}«Перемещение»{/H} туда, куда он должен пойти.\n" +
                "Moriarty ответит «Ясно» и передвинет его в этот ход.\n" +
                "{H}Не более двух персонажей за ход{/H}." +
            "{PAGE}{H}Чтобы убить{/H}, поставьте шаблон на убийцу\n" +
                "и {H}«Перемещение»{/H} на клетку жертвы.\n" +
                "Если он вооружен и дойдет туда в этот ход, он нападет." +
            "{PAGE}Поставьте {H}«Я отдам приказ…»{/H} на персонажа:\n" +
                "Moriarty не тронет его в этот ход.\n" +
                "Без приказов он играет сам.",
            "Играете за Watson, а Sherlock — ИИ? Направляйте его шаблонами.\n" +
                "Поставьте {H}«Я подозреваю, что этот фигурант — убийца.»{/H}\n" +
                "или сигнал {H}«Опасность»{/H} на персонажа." +
            "{PAGE}Ход за ходом Sherlock уводит от него всех, кто с ним в одной комнате.\n" +
                "В конце он обвиняет его." +
            "{PAGE}Передумали? Поставьте на того же персонажа\n" +
                "{H}«Я не думаю, что этот фигурант — убийца.»{/H}\n" +
                "Sherlock перестанет его подозревать.",
            "Чтобы сдаться, откройте {H}«Системные настройки»{/H}\n" +
                "в фазе команд." +
            "{PAGE}Выберите {H}«Сдаться»{/H}. Это считается поражением.\n" +
                "{H}Если в вашей команде есть другой человек{/H}, сначала спрашивают его:\n" +
                "если он не согласится за 20 секунд, партия продолжится." +
            "{PAGE}{H}Если игра закрылась или пропала связь{/H}, место сохраняется 15 минут.\n" +
                "Если остались другие люди, вашу роль ведет ИИ.\n" +
                "Чтобы вернуться, нажмите {H}«Открыть игру снова»{/H} в лаунчере\n" +
                "(организатор или один) или снова присоединитесь к нему (гость)." +
            "{PAGE}В игре выберите {H}«Вернуться»{/H}:\n" +
                "партия догонится, и вы снова получите свою роль.\n" +
                "{H}«Покинуть»{/H} или не успели вернуться: это поражение.",
            "В {H}асинхронной партии{/H} каждый отправляет команды,\n" +
                "когда есть время, и партия его ждет.\n" +
                "При создании комнаты отметьте {H}«Асинхронная партия»{/H}\n" +
                "на сервере сообщества, где это разрешено." +
            "{PAGE}Чтобы выйти, откройте {H}«Системные настройки»{/H} и выберите\n" +
                "{H}«Выйти пока»{/H}. Это не поражение." +
            "{PAGE}Чтобы вернуться, откройте {H}«Выберите комнату»{/H}\n" +
                "и нажмите на свою партию: она догонится, и вы получите свою роль.\n" +
                "{H}«Ваш ход»{/H} значит, что партия ждет вас.\n" +
                "Можно играть {H}до 5{/H} партий одновременно." +
            "{PAGE}У вас {H}3 дня на ход{/H}, иначе ваша сторона сдается.\n" +
                "{H}Чтобы сдаться из списка{/H}, нажмите на партию правой кнопкой\n" +
                "или {Y} (если вы один на своей стороне)." +
            "{PAGE}Нажмите {H}«Привязать Discord»{/H} в панели «Свой сервер» лаунчера.\n" +
                "Он сообщит, когда ваш ход и когда партия закончится.",
            "Ваши {H}последние 10 партий{/H} сохраняются на ПК.\n" +
                "Откройте их кнопкой {H}«Повторы»{/H} в меню игры.\n" +
                "Каждая показана такой, какой была, с её модами и сценарием." +
            "{PAGE}Нажмите на повтор, чтобы {H}посмотреть{/H} его,\n" +
                "или {H}«Удалить»{/H}, чтобы стереть." +
            "{PAGE}{H}Замок{/H} сохраняет повтор навсегда: он не входит в 10,\n" +
                "и его нельзя удалить. Нажмите ещё раз, чтобы снять замок." +
            "{PAGE}Во время просмотра {H}стрелки{/H} меняют ход,\n" +
                "а {H}«Выйти»{/H} возвращает назад." +
            "{PAGE}На последнем ходу {H}кнопка с ножом{/H} показывает, чем закончилась партия:\n" +
                "убийством или тем, что Sherlock его предотвратил.",
            "В {H}«Выберите комнату»{/H} нажмите на партию с пометкой {H}«Смотреть»{/H}.\n" +
                "У идущей публичной партии может быть {H}до 4 зрителей{/H}.\n" +
                "Приватные комнаты и асинхронные партии смотреть нельзя." +
            "{PAGE}Вы видите партию так же, как {H}Sherlock{/H}, но играть не можете.\n" +
                "{H}Значок глаза{/H} показывает, сколько человек смотрит." +
            "{PAGE}Чтобы выйти, откройте {H}«Системные настройки»{/H}\n" +
                "и выберите {H}«Выйти»{/H}.",
            "Revival добавляет или меняет {H}эти три настройки{/H} комнаты.\n" +
                "Их выбирает организатор, и они действуют для всех." +
            "{PAGE}{H}Лимит времени{/H}: теперь от 10 до 999 секунд в любой комнате.\n" +
                "{H}Макс. ходов{/H}: от 1 до 99.\n" +
                "Удобно для больших карт и своих сценариев." +
            "{PAGE}{H}Показать напарника{/H}: если настройка включена,\n" +
                "каждый Sherlock и Watson видит в списке игроков\n" +
                "значки всей команды детективов.",
            "В лаунчере откройте {H}Моды{/H} и положите картинки в папку модов.\n" +
                "Оригинальные шаблоны и аватары игры никогда не меняются." +
            "{PAGE}Картинка с несколькими {H}шаблонами{/H} делится на отдельные,\n" +
                "без фона.\n" +
                "В {H}«Сообщениях»{/H} можно задать, что говорит каждый шаблон в партии." +
            "{PAGE}В игре ваши шаблоны — в разделе {H}«Системные настройки»{/H},\n" +
                "на вкладке {H}«Настройки взаимодействий»{/H}.\n" +
                "Поместите их на любую из четырёх страниц." +
            "{PAGE}Ваши {H}аватары{/H} — там же, после иконок игры." +
            "{PAGE}В лаунчере, в {H}Моды → «Настройки»{/H}, выберите свой {H}курсор{/H}.\n" +
                "Его видите только вы." +
            "{PAGE}В лаунчере, в {H}Моды → «Музыка»{/H}, выберите свои песни\n" +
                "или другую музыку игры для каждого момента.\n" +
                "Её слышите только вы." +
            "{PAGE}В комнате все видят {H}моды всех игроков{/H}.\n" +
                "Если каких-то у вас нет, игра сначала спросит:\n" +
                "выберите {H}«Скачать и войти»{/H}.\n" +
                "Изменения ваших модов появятся, когда вы из неё выйдете.",
            "В лаунчере, в {H}Моды → «Модели»{/H}, дайте персонажу\n" +
                "другую 3D-модель, из игры или свою ({H}.fbx{/H} или {H}.glb{/H}).\n" +
                "Меняется только внешний вид.\n" +
                "Это работает и для {H}Sherlock{/H} и {H}Moriarty{/H}." +
            "{PAGE}{H}«Анимации»{/H}: замените стойку, ходьбу или бег персонажа\n" +
                "своими." +
            "{PAGE}{H}«Новые персонажи»{/H}: добавьте модель как нового персонажа\n" +
                "со своим именем, изображением и репликами.\n" +
                "Это может быть и новый предатель." +
            "{PAGE}В комнате откройте {H}«Выбор персонажей»{/H}.\n" +
                "Организатор отмечает, кто может появиться ({H}не меньше 6{/H});\n" +
                "в каждой партии выбираются 6 из них." +
            "{PAGE}В комнате все видят {H}модели всех игроков{/H}.\n" +
                "Если двое меняют одного персонажа,\n" +
                "действует модель того, кто вошёл раньше.\n" +
                "Чужие модели можно скрыть в {H}Моды → «Модели»{/H}.",
            "В лаунчере нажмите {H}«Сценарии»{/H}.\n" +
                "В поле {H}«Шаблон»{/H} выберите сценарий игры за основу\n" +
                "или откройте свой." +
            "{PAGE}{H}Щёлкните{/H} по комнате в списке, чтобы добавить её.\n" +
                "Комнаты можно перетаскивать, а клавиша {H}R{/H} их поворачивает." +
            "{PAGE}{H}Щёлкните правой кнопкой{/H} по двери, окну или комнате:\n" +
                "тайные ходы ({H}?{/H}), входы для диких собак ({H}W{/H}), утечки газа ({H}G{/H}).\n" +
                "Стартовые области ({H}S{/H}) можно перетаскивать." +
            "{PAGE}{H}«Обзор»{/H}: получайте сценарии, опубликованные другими игроками.\n" +
                "Делитесь своими кнопкой {H}«Опубликовать»{/H}." +
            "{PAGE}Включённые сценарии появляются {H}в списке комнаты{/H}\n" +
                "вместе со сценариями всех её игроков.",
        };

        static readonly string[] TitlesKo =
        {
            "컨트롤러",
            "AI 난이도",
            "Irene: Moriarty에게 지시하기",
            "Watson: Sherlock 이끌기",
            "기권과 대전 나가기",
            "비동기 대전",
            "리플레이",
            "대전 관전",
            "방 설정",
            "모드: 스탬프, 아바타, 커서",
            "3D 모델과 캐릭터",
            "나만의 스테이지",
        };

        static readonly string[] PagesKo =
        {
            "커서 이동, 클릭, 카메라 조작.\n" +
                "{LS}나 {RS}를 누르면 속도가 바뀝니다." +
            "{PAGE}대전에서 쓰는 버튼입니다.\n" +
                "{B}로 대화도 건너뛸 수 있습니다." +
            "{PAGE}방에서는 플레이어를 추가하거나 제거하고\n" +
                "AI의 난이도를 바꿀 수 있습니다." +
            "{PAGE}시스템 설정에서 쓰는 버튼입니다.",
            "방에서 방장은 AI 옆의 {H}렌치 아이콘{/H}을 눌러\n" +
                "난이도를 고를 수 있습니다." +
            "{PAGE}난이도를 클릭하세요. 설명에서 그 AI의 특징을 볼 수 있습니다.\n" +
                "어려울수록 승리 시 포인트가 많습니다." +
            "{PAGE}난이도는 {H}이 AI만{/H} 또는 {H}모든 AI{/H}에 적용할 수 있습니다.\n" +
                "{H}자리 비우기{/H}로 다른 플레이어가 들어올 자리를 만듭니다.",
            "Irene으로 플레이하는데 Moriarty가 AI인가요? 스탬프로 지시를 내리세요.\n" +
                "움직이게 할 캐릭터에 {H}'킬러는 내가 맡겠어!'{/H}를 놓으세요." +
            "{PAGE}그다음 보내고 싶은 곳에 {H}'이동'{/H} Ping을 놓으세요.\n" +
                "Moriarty가 '알겠습니다'라고 답하고 이번 턴에 움직입니다.\n" +
                "{H}한 턴에 캐릭터 2명까지{/H} 가능합니다." +
            "{PAGE}{H}살해하려면{/H} 킬러에게 스탬프를,\n" +
                "타깃이 있는 칸에 {H}'이동'{/H}을 놓으세요.\n" +
                "무기를 들고 있고 이번 턴에 도착할 수 있으면 공격합니다." +
            "{PAGE}캐릭터에 {H}'~(을)를 제어합니다'{/H}를 놓으면\n" +
                "Moriarty는 이번 턴에 그 캐릭터를 건드리지 않습니다.\n" +
                "지시가 없으면 혼자 플레이합니다.",
            "Watson으로 플레이하는데 Sherlock이 AI인가요? 스탬프로 이끄세요.\n" +
                "캐릭터에 {H}'킬러로 의심하고 있습니다.'{/H}나\n" +
                "{H}'위험'{/H} Ping을 놓으세요." +
            "{PAGE}Sherlock이 매 턴 같은 방에 있는 사람들을\n" +
                "그 캐릭터에게서 떼어 놓습니다.\n" +
                "마지막에는 그 캐릭터를 지목합니다." +
            "{PAGE}생각이 바뀌었나요?\n" +
                "같은 캐릭터에 {H}'킬러가 아니라고 생각합니다.'{/H}를 놓으면\n" +
                "Sherlock이 의심을 멈춥니다.",
            "기권하려면 지시 단계 중에\n" +
                "{H}'시스템 설정'{/H}을 여세요." +
            "{PAGE}{H}'기권'{/H}을 고르세요. 패배로 처리됩니다.\n" +
                "{H}팀에 다른 사람이 있으면{/H} 먼저 그 사람에게 묻습니다.\n" +
                "20초 안에 동의하지 않으면 대전은 계속됩니다." +
            "{PAGE}{H}게임이 닫히거나 연결이 끊기면{/H} 자리는 15분 동안 유지됩니다.\n" +
                "다른 사람이 플레이 중이면 AI가 역할을 맡습니다.\n" +
                "돌아가려면 런처에서 {H}'게임 다시 열기'{/H}를 누르거나(방장·혼자)\n" +
                "방장에게 다시 참가하세요(게스트)." +
            "{PAGE}게임에서 {H}'다시 참가'{/H}를 고르세요.\n" +
                "대전을 따라잡고 역할을 되찾습니다.\n" +
                "{H}'포기'{/H}하거나 제시간에 돌아오지 않으면 패배로 처리됩니다.",
            "{H}비동기 대전{/H}에서는 각자 시간이 날 때 지시를 보내고,\n" +
                "대전은 그것을 기다립니다.\n" +
                "허용하는 커뮤니티 서버에서 방을 만들 때\n" +
                "{H}'비동기 대전'{/H}에 체크하세요." +
            "{PAGE}나가려면 {H}'시스템 설정'{/H}을 열고\n" +
                "{H}'잠시 나가기'{/H}를 고르세요. 패배가 아닙니다." +
            "{PAGE}돌아가려면 {H}방 선택{/H}에서 내 대전을 클릭하세요.\n" +
                "대전을 따라잡고 역할을 되찾습니다.\n" +
                "{H}'당신의 차례'{/H}는 대전이 당신을 기다린다는 뜻입니다.\n" +
                "{H}동시에 5개까지{/H} 할 수 있습니다." +
            "{PAGE}{H}턴마다 3일{/H}이며, 넘기면 그쪽이 기권합니다.\n" +
                "{H}목록에서 기권하려면{/H} 대전을 우클릭하거나 {Y}를 누르세요\n" +
                "(내 편에 나 혼자일 때)." +
            "{PAGE}런처의 개인 서버 패널에서\n" +
                "{H}'Discord 연동'{/H}을 클릭하세요.\n" +
                "당신의 차례일 때와 대전이 끝날 때 알려 줍니다.",
            "{H}최근 10개의 대전{/H}이 PC에 저장됩니다.\n" +
                "플레이 메뉴의 {H}'리플레이'{/H}로 엽니다.\n" +
                "모드와 스테이지까지 대전 당시 그대로 나옵니다." +
            "{PAGE}리플레이를 클릭하면 {H}볼 수 있고{/H},\n" +
                "{H}'삭제'{/H}로 지웁니다." +
            "{PAGE}{H}자물쇠{/H}를 누르면 계속 보관됩니다. 10개에 포함되지 않고\n" +
                "삭제할 수 없습니다. 다시 누르면 해제됩니다." +
            "{PAGE}보는 중에는 {H}화살표{/H}로 턴을 바꾸고,\n" +
                "{H}'종료'{/H}로 돌아갑니다." +
            "{PAGE}마지막 턴에서는 {H}칼 버튼{/H}으로 대전의 결말을 볼 수 있습니다.\n" +
                "살해 장면, 또는 Sherlock이 막는 장면입니다.",
            "{H}방 선택{/H}에서 {H}'관전'{/H}이 뜬 대전을 클릭하세요.\n" +
                "진행 중인 공개 대전을 {H}4명까지{/H} 관전할 수 있습니다.\n" +
                "비공개 방과 비동기 대전은 관전할 수 없습니다." +
            "{PAGE}{H}Sherlock{/H}의 시점으로 보지만, 플레이는 할 수 없습니다.\n" +
                "{H}눈 아이콘{/H}은 관전 중인 인원입니다." +
            "{PAGE}그만 보려면 {H}'시스템 설정'{/H}을 열고\n" +
                "{H}'나가기'{/H}를 고르세요.",
            "Revival은 방의 {H}이 세 가지 설정{/H}을 추가하거나 바꿨습니다.\n" +
                "방장이 정하며 모두에게 적용됩니다." +
            "{PAGE}{H}제한 시간{/H}: 이제 어떤 방에서든 10~999초.\n" +
                "{H}최대 턴 수{/H}: 1~99.\n" +
                "큰 맵과 나만의 스테이지에 유용합니다." +
            "{PAGE}{H}파트너 공개{/H}: 켜면 모든 Sherlock과 Watson이\n" +
                "플레이어 목록에서 탐정 팀 전원의 아이콘을 볼 수 있습니다.",
            "런처에서 {H}모드{/H}를 열고 이미지를 모드 폴더에 넣으세요.\n" +
                "게임의 원래 스탬프와 아바타는 절대 바뀌지 않습니다." +
            "{PAGE}여러 {H}스탬프{/H}가 담긴 이미지는 배경 없이 하나씩 나뉩니다.\n" +
                "{H}'메시지'{/H}에서 각 스탬프가 대전 중에 할 말을 정할 수 있습니다." +
            "{PAGE}게임에서는 {H}'시스템 설정'{/H}의 {H}'의사소통 설정'{/H}에 스탬프가 있습니다.\n" +
                "네 페이지 중 어디에나 넣을 수 있습니다." +
            "{PAGE}{H}아바타{/H}도 같은 곳, 게임의 아이콘 뒤에 있습니다." +
            "{PAGE}런처의 {H}모드 → '설정'{/H}에서 나만의 {H}커서{/H}를 고르세요.\n" +
                "나에게만 보입니다." +
            "{PAGE}런처의 {H}모드 → 'BGM'{/H}에서 내 노래나\n" +
                "게임의 다른 BGM을 장면마다 고를 수 있습니다.\n" +
                "나에게만 들립니다." +
            "{PAGE}방에서는 {H}모두의 모드{/H}가 모두에게 보입니다.\n" +
                "없는 모드가 있으면 게임이 먼저 묻습니다.\n" +
                "{H}'내려받고 참가'{/H}를 고르세요.\n" +
                "모드 변경 사항은 방을 나가면 나타납니다.",
            "런처의 {H}모드 → '모델'{/H}에서 캐릭터에 다른 3D 모델을 입힙니다.\n" +
                "게임의 모델이나 내 모델({H}.fbx{/H} 또는 {H}.glb{/H})을 쓸 수 있습니다.\n" +
                "모습만 바뀝니다.\n" +
                "{H}Sherlock{/H}과 {H}Moriarty{/H}도 바꿀 수 있습니다." +
            "{PAGE}{H}'애니메이션'{/H}: 캐릭터의 대기, 걷기, 달리기를\n" +
                "내 것으로 바꿉니다." +
            "{PAGE}{H}'새 캐릭터'{/H}: 이름·이미지·대사를 가진\n" +
                "새 캐릭터로 모델을 추가합니다.\n" +
                "새 배신자로도 만들 수 있습니다." +
            "{PAGE}방에서 {H}'캐릭터 선택'{/H}을 여세요.\n" +
                "방장이 나올 수 있는 캐릭터를 체크하면({H}6명 이상{/H}),\n" +
                "대전마다 6명이 뽑힙니다." +
            "{PAGE}방에서는 {H}모두의 모델{/H}이 모두에게 보입니다.\n" +
                "두 사람이 같은 캐릭터를 바꿨다면\n" +
                "먼저 들어온 사람의 것이 적용됩니다.\n" +
                "다른 사람의 모델은 {H}모드 → '모델'{/H}에서 숨길 수 있습니다.",
            "런처에서 {H}'스테이지'{/H}를 누르세요.\n" +
                "{H}'템플릿'{/H}에서 바탕이 될 게임의 스테이지를 고르거나\n" +
                "내 스테이지를 여세요." +
            "{PAGE}목록의 방을 {H}클릭{/H}하면 추가됩니다.\n" +
                "방은 드래그해서 옮기고, {H}R{/H} 키로 돌립니다." +
            "{PAGE}문, 창문, 방을 {H}오른쪽 클릭{/H}하면\n" +
                "비밀 통로({H}?{/H}), 들개 입구({H}W{/H}), 가스 누출({H}G{/H})을 정할 수 있습니다.\n" +
                "시작 칸({H}S{/H})은 드래그해서 옮깁니다." +
            "{PAGE}{H}'둘러보기'{/H}: 다른 플레이어가 공개한 스테이지를 받습니다.\n" +
                "내 스테이지는 {H}'공개'{/H}로 공유하세요." +
            "{PAGE}켜 둔 스테이지는 {H}방의 스테이지 목록{/H}에 나옵니다.\n" +
                "방에 있는 모두의 스테이지도 함께 나옵니다.",
        };

        static readonly string[] TitlesZhCn =
        {
            "手柄",
            "AI难度",
            "Irene：向Moriarty下令",
            "Watson：引导Sherlock",
            "认输与退出对战",
            "异步对战",
            "回放",
            "观战",
            "房间设置",
            "模组：表情、头像与光标",
            "3D模型与角色",
            "自制场景",
        };

        static readonly string[] PagesZhCn =
        {
            "移动光标、点击和控制视角。\n" +
                "按下{LS}或{RS}可更改速度。" +
            "{PAGE}对战中使用的按钮。\n" +
                "{B}也可以跳过对话。" +
            "{PAGE}在房间里，可以添加或移除玩家，\n" +
                "并更改AI的难度。" +
            "{PAGE}系统设置中使用的按钮。",
            "在房间中，房主可以点击AI旁的{H}扳手图标{/H}\n" +
                "来选择它的难度。" +
            "{PAGE}点击难度。说明会显示该AI的特点。\n" +
                "难度越高，获胜时得到的积分越多。" +
            "{PAGE}难度可以应用于{H}仅此 AI{/H}或{H}所有 AI{/H}。\n" +
                "{H}空出位置{/H}可以让其他玩家加入。",
            "扮演Irene，而Moriarty是AI？用表情向他下令。\n" +
                "把{H}“我来控制杀手！”{/H}放在希望他移动的角色上。" +
            "{PAGE}再把{H}“移动”{/H}Ping放在希望该角色前往的地方。\n" +
                "Moriarty会回答“明白”，并在本回合移动该角色。\n" +
                "{H}每回合最多两个角色{/H}。" +
            "{PAGE}{H}要刺杀{/H}，把表情放在杀手身上，\n" +
                "并把{H}“移动”{/H}放在刺杀目标所在的格子上。\n" +
                "若杀手持有武器且本回合能到达，就会出手。" +
            "{PAGE}把{H}“我要控制……”{/H}放在角色上：\n" +
                "Moriarty本回合不会动该角色。\n" +
                "若你不下令，他会自行行动。",
            "扮演Watson，而Sherlock是AI？用表情引导他。\n" +
                "把{H}“怀疑是杀手。”{/H}或{H}“危险”{/H}Ping\n" +
                "放在一个角色上。" +
            "{PAGE}Sherlock会每回合把同一房间里的人从该角色身边带走。\n" +
                "最后，他会指认该角色。" +
            "{PAGE}改变主意了？\n" +
                "把{H}“声称不是杀手。”{/H}放在同一角色上：\n" +
                "Sherlock就不再怀疑该角色。",
            "要认输，请在指令阶段\n" +
                "打开{H}“系统设置”{/H}。" +
            "{PAGE}选择{H}“认输”{/H}，计为失败。\n" +
                "{H}队伍中有其他真人玩家时{/H}，会先询问对方：\n" +
                "对方20秒内未同意则对战继续。" +
            "{PAGE}{H}如果游戏关闭或断线{/H}，你的位置会保留15分钟。\n" +
                "若仍有其他真人玩家，AI会接替你的身份。\n" +
                "要回来，请在启动器中点击{H}“重新打开游戏”{/H}（房主或单人），\n" +
                "或再次加入房主（客人）。" +
            "{PAGE}在游戏中选择{H}“重新加入”{/H}：\n" +
                "对战会追上进度，你接回自己的身份。\n" +
                "{H}“放弃”{/H}或未及时回来，计为失败。",
            "在{H}异步对战{/H}中，每个人有空时再发送指令，\n" +
                "对战会等他们。\n" +
                "在允许的社区服务器上，\n" +
                "创建房间时勾选{H}“异步对战”{/H}。" +
            "{PAGE}要离开，请打开{H}“系统设置”{/H}，\n" +
                "选择{H}“暂时离开”{/H}。不算失败。" +
            "{PAGE}要回来，请打开{H}选择房间{/H}并点击你的对战。\n" +
                "对战会追上进度，你接回自己的身份。\n" +
                "{H}“轮到你了”{/H}表示对战正在等你。\n" +
                "最多可{H}同时进行5场{/H}。" +
            "{PAGE}{H}每回合3天{/H}，超时则该方认输。\n" +
                "{H}要从列表认输{/H}，请右键点击对战，或按{Y}\n" +
                "（你方只有你一人时）。" +
            "{PAGE}请在启动器的自建服务器栏中\n" +
                "点击{H}“关联Discord”{/H}。\n" +
                "轮到你时和对战结束时会通知你。",
            "{H}最近10场对战{/H}会保存在你的电脑上。\n" +
                "可从游戏菜单的{H}“回放”{/H}打开。\n" +
                "回放按对战当时的样子显示，包括模组和场景。" +
            "{PAGE}点击回放即可{H}观看{/H}，{H}“删除”{/H}可将其删除。" +
            "{PAGE}{H}锁{/H}可永久保留回放：不计入10场，也无法删除。\n" +
                "再点一次即可解锁。" +
            "{PAGE}观看时，{H}箭头{/H}切换回合，{H}“结束”{/H}返回。" +
            "{PAGE}在最后一回合，{H}刀的按钮{/H}会显示对战的结局：\n" +
                "刺杀，或被Sherlock阻止。",
            "在{H}选择房间{/H}中，点击标有{H}“观战”{/H}的对战。\n" +
                "进行中的公开对战{H}最多4人{/H}观战。\n" +
                "私人房间和异步对战无法观战。" +
            "{PAGE}你会以{H}Sherlock{/H}的视角观看，但无法游玩。\n" +
                "{H}眼睛图标{/H}显示观战人数。" +
            "{PAGE}要停止观战，请打开{H}“系统设置”{/H}，选择{H}“离开”{/H}。",
            "Revival新增或更改了房间的{H}这三项设置{/H}。\n" +
                "由房主设定，对所有人生效。" +
            "{PAGE}{H}限制时间{/H}：现在任何房间都可设为10到999秒。\n" +
                "{H}最大回合数{/H}：1到99。\n" +
                "适合大地图和自制场景。" +
            "{PAGE}{H}显示搭档{/H}：开启后，所有Sherlock和Watson\n" +
                "都能在玩家列表中看到整个侦探阵营的图标。",
            "在启动器中打开{H}模组{/H}，把图片放进模组文件夹。\n" +
                "游戏原有的表情和头像绝不会改变。" +
            "{PAGE}包含多个{H}表情{/H}的图片会被拆分成单独的表情，\n" +
                "并去除背景。\n" +
                "在{H}“消息”{/H}中可设定每个表情在对战中说的话。" +
            "{PAGE}在游戏中，你的表情在{H}“系统设置”{/H}的\n" +
                "{H}“交流设置”{/H}里。\n" +
                "可以放到四个页面中的任意一页。" +
            "{PAGE}你的{H}头像{/H}也在同一处，排在游戏的图标之后。" +
            "{PAGE}在启动器的{H}模组 → “设置”{/H}中，选择你自己的{H}光标{/H}。\n" +
                "只有你能看到。" +
            "{PAGE}在启动器的{H}模组 → “音乐”{/H}中，为每个时刻选择\n" +
                "你自己的歌曲或游戏里的其他音乐。\n" +
                "只有你能听到。" +
            "{PAGE}在房间里，大家都能看到{H}所有人的模组{/H}。\n" +
                "如果你缺少其中的模组，游戏会先询问：\n" +
                "选择{H}“下载并加入”{/H}。\n" +
                "模组的更改会在你离开房间后显示。",
            "在启动器的{H}模组 → “模型”{/H}中，给角色换上另一个3D模型，\n" +
                "游戏中的或你自己的（{H}.fbx{/H}或{H}.glb{/H}）均可。\n" +
                "只改变外观。\n" +
                "{H}Sherlock{/H}和{H}Moriarty{/H}也可以更换。" +
            "{PAGE}{H}“动画”{/H}：把角色的待机、行走或奔跑\n" +
                "换成你自己的。" +
            "{PAGE}{H}“新角色”{/H}：把模型作为新角色加入，\n" +
                "拥有自己的名字、图片和台词。\n" +
                "也可以作为新的背叛者。" +
            "{PAGE}在房间中打开{H}“角色选择”{/H}。\n" +
                "房主勾选可以出场的角色（{H}至少6个{/H}），\n" +
                "每场对战抽取6个。" +
            "{PAGE}在房间中，所有人都会看到{H}所有人的模型{/H}。\n" +
                "如果两人改了同一个角色，\n" +
                "以先进入的人为准。\n" +
                "可以在{H}模组 → “模型”{/H}中隐藏其他人的模型。",
            "在启动器中点击{H}“场景”{/H}。\n" +
                "在{H}“模板”{/H}中选择一个游戏场景作为起点，\n" +
                "或打开你自己的场景。" +
            "{PAGE}{H}点击{/H}列表中的房间即可添加。\n" +
                "拖动房间可以移动，按{H}R{/H}键可以旋转。" +
            "{PAGE}{H}右键点击{/H}门、窗或房间，\n" +
                "可设置密道（{H}?{/H}）、野狗的入口（{H}W{/H}）和燃气泄漏（{H}G{/H}）。\n" +
                "拖动起始区域（{H}S{/H}）可以移动。" +
            "{PAGE}{H}“浏览”{/H}：获取其他玩家发布的场景。\n" +
                "用{H}“发布”{/H}分享你自己的场景。" +
            "{PAGE}你启用的场景会出现在{H}房间的场景列表{/H}中，\n" +
                "房间里所有人的场景也会一起显示。",
        };

        static readonly string[] TitlesZhTw =
        {
            "控制器",
            "AI難度",
            "Irene：對Moriarty下指示",
            "Watson：引導Sherlock",
            "投降與退出對戰",
            "非同步對戰",
            "重播",
            "觀戰",
            "房間設定",
            "模組：貼圖、頭像與游標",
            "3D模型與角色",
            "自製場景",
        };

        static readonly string[] PagesZhTw =
        {
            "移動游標、點擊和控制鏡頭。\n" +
                "按下{LS}或{RS}可變更速度。" +
            "{PAGE}對戰中使用的按鈕。\n" +
                "{B}也可以略過對話。" +
            "{PAGE}在房間裡，可以新增或移除玩家，\n" +
                "並變更AI的難度。" +
            "{PAGE}系統設定中使用的按鈕。",
            "在房間中，房主可以點擊AI旁的{H}扳手圖示{/H}\n" +
                "來選擇它的難度。" +
            "{PAGE}點擊難度。說明會顯示該AI的特點。\n" +
                "難度越高，獲勝時得到的點數越多。" +
            "{PAGE}難度可以套用到{H}僅此 AI{/H}或{H}所有 AI{/H}。\n" +
                "{H}空出位置{/H}可以讓其他玩家加入。",
            "扮演Irene，而Moriarty是AI？用貼圖對他下指示。\n" +
                "把{H}「兇手交給我！」{/H}放在希望他移動的角色上。" +
            "{PAGE}再把{H}「移動」{/H}Ping放在希望該角色前往的地方。\n" +
                "Moriarty會回答「了解」，並在本回合移動該角色。\n" +
                "{H}每回合最多兩個角色{/H}。" +
            "{PAGE}{H}要殺害{/H}，把貼圖放在兇手身上，\n" +
                "並把{H}「移動」{/H}放在目標所在的格子。\n" +
                "若兇手持有武器且本回合能抵達，就會出手。" +
            "{PAGE}把{H}「我要指揮……」{/H}放在角色上：\n" +
                "Moriarty本回合不會動該角色。\n" +
                "若你不下指示，他會自行行動。",
            "扮演Watson，而Sherlock是AI？用貼圖引導他。\n" +
                "把{H}「懷疑是兇手。」{/H}或{H}「危險」{/H}Ping\n" +
                "放在角色上。" +
            "{PAGE}Sherlock會每回合把同一房間的人從該角色身邊帶開。\n" +
                "最後，他會指認該角色。" +
            "{PAGE}改變主意了？\n" +
                "把{H}「澄清不是兇手。」{/H}放在同一角色上：\n" +
                "Sherlock便不再懷疑該角色。",
            "要投降，請在指令階段\n" +
                "開啟{H}「系統設定」{/H}。" +
            "{PAGE}選擇{H}「投降」{/H}，記為敗北。\n" +
                "{H}隊伍中有其他真人玩家時{/H}，會先詢問對方：\n" +
                "對方20秒內未同意則對戰繼續。" +
            "{PAGE}{H}如果遊戲關閉或斷線{/H}，你的位置會保留15分鐘。\n" +
                "若還有其他真人玩家，AI會接替你的角色。\n" +
                "要回來，請在啟動器中點擊{H}「重新開啟遊戲」{/H}（房主或單人），\n" +
                "或再次加入房主（客人）。" +
            "{PAGE}在遊戲中選擇{H}「重新加入」{/H}：\n" +
                "對戰會追上進度，你接回自己的角色。\n" +
                "{H}「放棄」{/H}或未及時回來，記為敗北。",
            "在{H}非同步對戰{/H}中，每個人有空時再送出指令，\n" +
                "對戰會等他們。\n" +
                "在允許的社群伺服器上，\n" +
                "建立房間時勾選{H}「非同步對戰」{/H}。" +
            "{PAGE}要離開，請開啟{H}「系統設定」{/H}，\n" +
                "選擇{H}「暫時離開」{/H}。不算敗北。" +
            "{PAGE}要回來，請開啟{H}選擇房間{/H}並點擊你的對戰。\n" +
                "對戰會追上進度，你接回自己的角色。\n" +
                "{H}「輪到你了」{/H}表示對戰正在等你。\n" +
                "最多可{H}同時進行5場{/H}。" +
            "{PAGE}{H}每回合3天{/H}，逾時則該方投降。\n" +
                "{H}要從列表投降{/H}，請按右鍵點擊對戰，或按{Y}\n" +
                "（己方只有你一人時）。" +
            "{PAGE}請在啟動器的自架伺服器欄中\n" +
                "點擊{H}「連結Discord」{/H}。\n" +
                "輪到你時和對戰結束時會通知你。",
            "{H}最近10場對戰{/H}會保存在你的電腦上。\n" +
                "可從遊戲選單的{H}「重播」{/H}開啟。\n" +
                "重播按對戰當時的樣子顯示，包括模組和場景。" +
            "{PAGE}點擊重播即可{H}觀看{/H}，{H}「刪除」{/H}可將其刪除。" +
            "{PAGE}{H}鎖{/H}可永久保留重播：不計入10場，也無法刪除。\n" +
                "再點一次即可解鎖。" +
            "{PAGE}觀看時，{H}箭頭{/H}切換回合，{H}「結束」{/H}返回。" +
            "{PAGE}在最後一回合，{H}刀的按鈕{/H}會顯示對戰的結局：\n" +
                "殺害，或被Sherlock阻止。",
            "在{H}選擇房間{/H}中，點擊標有{H}「觀戰」{/H}的對戰。\n" +
                "進行中的公開對戰{H}最多4人{/H}觀戰。\n" +
                "私人房間和非同步對戰無法觀戰。" +
            "{PAGE}你會以{H}Sherlock{/H}的視角觀看，但無法遊玩。\n" +
                "{H}眼睛圖示{/H}顯示觀戰人數。" +
            "{PAGE}要停止觀戰，請開啟{H}「系統設定」{/H}，選擇{H}「離開」{/H}。",
            "Revival新增或更改了房間的{H}這三項設定{/H}。\n" +
                "由房主設定，套用到所有人。" +
            "{PAGE}{H}限制時間{/H}：現在任何房間都能設為10到999秒。\n" +
                "{H}最多回合數{/H}：1到99。\n" +
                "適合大地圖與自製場景。" +
            "{PAGE}{H}顯示搭檔{/H}：開啟後，所有Sherlock與Watson\n" +
                "都能在玩家列表中看到整個偵探陣營的圖示。",
            "在啟動器中開啟{H}模組{/H}，把圖片放進模組資料夾。\n" +
                "遊戲原本的貼圖和頭像絕不會改變。" +
            "{PAGE}含有多張{H}貼圖{/H}的圖片會被拆成單張貼圖，\n" +
                "並去除背景。\n" +
                "在{H}「訊息」{/H}中可設定每張貼圖在對戰中說的話。" +
            "{PAGE}在遊戲中，你的貼圖在{H}「系統設定」{/H}的\n" +
                "{H}「對話設定」{/H}裡。\n" +
                "可以放到四個頁面中的任何一頁。" +
            "{PAGE}你的{H}頭像{/H}也在同一處，排在遊戲的圖示之後。" +
            "{PAGE}在啟動器的{H}模組 → 「設定」{/H}中，選擇你自己的{H}游標{/H}。\n" +
                "只有你看得到。" +
            "{PAGE}在啟動器的{H}模組 → 「音樂」{/H}中，為每個時刻選擇\n" +
                "你自己的歌曲或遊戲裡的其他音樂。\n" +
                "只有你聽得到。" +
            "{PAGE}在房間裡，大家都看得到{H}所有人的模組{/H}。\n" +
                "如果你缺少其中的模組，遊戲會先詢問：\n" +
                "選擇{H}「下載並加入」{/H}。\n" +
                "模組的變更會在你離開房間後顯示。",
            "在啟動器的{H}模組 → 「模型」{/H}中，替角色換上另一個3D模型，\n" +
                "遊戲中的或你自己的（{H}.fbx{/H}或{H}.glb{/H}）皆可。\n" +
                "只改變外觀。\n" +
                "{H}Sherlock{/H}和{H}Moriarty{/H}也可以更換。" +
            "{PAGE}{H}「動畫」{/H}：把角色的待機、走路或跑步\n" +
                "換成你自己的。" +
            "{PAGE}{H}「新角色」{/H}：把模型作為新角色加入，\n" +
                "擁有自己的名字、圖片與台詞。\n" +
                "也可以作為新的背叛者。" +
            "{PAGE}在房間中開啟{H}「角色選擇」{/H}。\n" +
                "房主勾選可以登場的角色（{H}至少6個{/H}），\n" +
                "每場對戰抽出6個。" +
            "{PAGE}在房間中，所有人都會看到{H}所有人的模型{/H}。\n" +
                "如果兩人改了同一個角色，\n" +
                "以先進入的人為準。\n" +
                "可以在{H}模組 → 「模型」{/H}中隱藏其他人的模型。",
            "在啟動器中點選{H}「場景」{/H}。\n" +
                "在{H}「範本」{/H}中選擇一個遊戲場景作為起點，\n" +
                "或開啟你自己的場景。" +
            "{PAGE}{H}點選{/H}列表中的房間即可新增。\n" +
                "拖曳房間可以移動，按{H}R{/H}鍵可以旋轉。" +
            "{PAGE}{H}右鍵點選{/H}門、窗或房間，\n" +
                "可設定密道（{H}?{/H}）、野狗的入口（{H}W{/H}）和瓦斯外洩（{H}G{/H}）。\n" +
                "拖曳起始區塊（{H}S{/H}）可以移動。" +
            "{PAGE}{H}「瀏覽」{/H}：取得其他玩家發布的場景。\n" +
                "用{H}「發布」{/H}分享你自己的場景。" +
            "{PAGE}你啟用的場景會出現在{H}房間的場景列表{/H}中，\n" +
                "房間內所有人的場景也會一起顯示。",
        };

        static readonly string[][] TitlesAll = { TitlesJa, TitlesEn, TitlesFr, TitlesIt, TitlesDe, TitlesEs, TitlesPt, TitlesRu, TitlesKo, TitlesZhCn, TitlesZhTw };
        static readonly string[][] PagesAll = { PagesJa, PagesEn, PagesFr, PagesIt, PagesDe, PagesEs, PagesPt, PagesRu, PagesKo, PagesZhCn, PagesZhTw };

        // One picture per page, like the game's own tips (plugin/guide/<name>.jpg, 860x480), in the topics' order.
        static readonly string[][] Pictures =
        {
            new[] { "controller1", "controller2", "controller3", "controller4" },   // Controller
            new[] { "ai1", "ai2", "ai3" },   // AI difficulty
            new[] { "irene1", "irene2", "irene3", "irene4" },   // Irene: giving Moriarty orders
            new[] { "watson1", "watson2", "watson3" },   // Watson: guiding Sherlock
            new[] { "forfeit1", "forfeit2", "forfeit3", "forfeit4" },   // Forfeiting and leaving a match
            new[] { "async1", "async2", "async3", "async4", "async5" },   // Async matches
            new[] { "replays1", "replays2", "replays3", "replays4", "replays5" },   // Replays
            new[] { "watching1", "watching2", "watching3" },   // Watching matches
            new[] { "room1", "room2", "room3" },   // Room settings
            new[] { "mods1", "mods2", "mods3", "mods4", "mods5", "mods6", "mods7" },   // Mods
            new[] { "models1", "models2", "models3", "models4", "models5" },   // 3D models and characters
            new[] { "scenarios1", "scenarios2", "scenarios3", "scenarios4", "scenarios5" },   // Custom scenarios
        };
        public static string Picture(int t, int page) => Pictures[t][page];

        // The controller's pictures don't have its buttons drawn: they go on top, with the icons of the controller in use.
        // Button, centre and size, in pixels of the picture (860x480).
        static readonly System.Collections.Generic.Dictionary<string, (string btn, float x, float y, float size)[]> Icons = new()
        {
            ["controller1"] = new[] { ("lstick", 180f, 160f, 58f), ("a", 136f, 400f, 54f), ("rstick", 610f, 236f, 58f), ("lb", 474f, 346f, 60f), ("rb", 746f, 346f, 60f), ("lt", 430f, 112f, 50f), ("rt", 804f, 112f, 50f) },
            ["controller2"] = new[] { ("back", 184f, 67f, 44f), ("dpad_left", 520f, 94f, 48f), ("dpad_right", 584f, 94f, 48f), ("dpad_up", 784f, 38f, 44f), ("start", 692f, 70f, 44f), ("x", 80f, 441f, 46f), ("b", 396f, 441f, 46f), ("y", 598f, 441f, 46f) },
            ["controller3"] = new[] { ("y", 721f, 175f, 44f), ("dpad_left", 775f, 175f, 46f), ("dpad_down", 775f, 254f, 46f), ("dpad_right", 775f, 331f, 46f) },
            ["controller4"] = new[] { ("lb", 55f, 68f, 28f), ("rb", 829f, 68f, 28f), ("back", 58f, 451f, 27f), ("start", 588f, 451f, 27f), ("b", 730f, 451f, 27f) },
        };
        public static (string btn, float x, float y, float size)[] PictureIcons(string picture) =>
            picture != null && Icons.TryGetValue(picture, out var i) ? i : null;

        public static int Count => TitlesEs.Length;
        public static string TopicTitle(int t, int lang) => TitlesAll[L(lang)][t];
        public static string Page(int t, int lang) => PagesAll[L(lang)][t];
    }
}
