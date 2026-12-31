namespace ZLTransmitter.Services;

// Textos do programa em três idiomas. A chave é o texto em português; "pt" é o idioma original.
// T("texto", args) devolve o texto no idioma atual, com {0}, {1}... substituídos por args.
public static class Loc
{
    public static string Lang { get; set; } = "pt";

    private static readonly Dictionary<string, (string En, string Es)> Map = new();

    static Loc()
    {
        Add("Envio de tela por NDI", "Screen sending over NDI", "Envío de pantalla por NDI");
        Add("Apoiar projeto", "Support project", "Apoyar proyecto");
        Add("Como usar", "How to use", "Cómo usar");
        Add("Sobre", "About", "Acerca de");
        Add("Tema escuro", "Dark theme", "Tema oscuro");
        Add("Tema claro", "Light theme", "Tema claro");
        Add("Seguir o Windows", "Follow Windows", "Seguir Windows");
        Add("Idioma", "Language", "Idioma");

        Add("TRANSMISSÃO", "BROADCAST", "TRANSMISIÓN");
        Add("Pronto para transmitir", "Ready to transmit", "Listo para transmitir");
        Add("Nenhum receptor conectado.", "No receiver connected.", "Ningún receptor conectado.");
        Add("Liberar imagem", "Release image", "Liberar imagen");
        Add("Bloquear imagem", "Lock image", "Bloquear imagen");
        Add("Ocultar imagem", "Hide image", "Ocultar imagen");
        Add("Mostrar imagem", "Show image", "Mostrar imagen");
        Add("Iniciar transmissão", "Start transmission", "Iniciar transmisión");
        Add("Parar transmissão", "Stop transmission", "Detener transmisión");

        Add("FONTE", "SOURCE", "FUENTE");
        Add("Nome da fonte NDI (aparece no receptor)", "NDI source name (shown on the receiver)", "Nombre de la fuente NDI (aparece en el receptor)");
        Add("Atualizar", "Refresh", "Actualizar");
        Add("Mostrar cursor", "Show cursor", "Mostrar cursor");
        Add("Monitor", "Monitor", "Monitor");
        Add("Janela", "Window", "Ventana");
        Add("(principal)", "(primary)", "(principal)");
        Add("Monitor {0} · {1}×{2}{3}", "Monitor {0} · {1}×{2}{3}", "Monitor {0} · {1}×{2}{3}");
        Add("Informe um nome para a fonte NDI.", "Enter a name for the NDI source.", "Ingresa un nombre para la fuente NDI.");
        Add("Selecione uma fonte de captura válida.", "Select a valid capture source.", "Selecciona una fuente de captura válida.");
        Add("Escolha uma janela em Fonte (modo Janela).", "Choose a window in Source (Window mode).", "Elige una ventana en Fuente (modo Ventana).");

        Add("PRIVACIDADE", "PRIVACY", "PRIVACIDAD");
        Add("Permitir WhatsApp", "Allow WhatsApp", "Permitir WhatsApp");
        Add("Permitir Telegram", "Allow Telegram", "Permitir Telegram");
        Add("App não permitido na tela bloqueia a imagem.", "A non-allowed app on screen blocks the image.", "Una app no permitida en pantalla bloquea la imagen.");

        Add("ÁUDIO", "AUDIO", "AUDIO");
        Add("Enviar o áudio deste computador", "Send this computer's audio", "Enviar el audio de esta computadora");
        Add("Saída de áudio que será enviada:", "Audio output to send:", "Salida de audio que se enviará:");
        Add("Áudio não disponível nesta saída", "Audio not available on this output", "Audio no disponible en esta salida");
        Add("O formato de áudio desta saída não é suportado. O vídeo continua sendo enviado.", "This output's audio format is not supported. Video is still being sent.", "El formato de audio de esta salida no es compatible. El video sigue enviándose.");

        Add("ACESSO", "ACCESS", "ACCESO");
        Add("Modo rápido", "Fast mode", "Modo rápido");
        Add("Envia sem pedir autorização.", "Sends without asking for authorization.", "Envía sin pedir autorización.");
        Add("Modo protegido", "Protected mode", "Modo protegido");
        Add("Só envia para o IP autorizado, depois de liberar.", "Only sends to the authorized IP, after releasing.", "Solo envía a la IP autorizada, después de liberar.");
        Add("IP autorizado", "Authorized IP", "IP autorizada");
        Add("Quando o receptor deste IP estiver conectado, clique em Liberar imagem.", "When the receiver at this IP is connected, click Release image.", "Cuando el receptor de esta IP esté conectado, haz clic en Liberar imagen.");
        Add("No modo protegido, informe o IP do computador que pode receber.", "In protected mode, enter the IP of the computer that may receive.", "En modo protegido, ingresa la IP de la computadora que puede recibir.");
        Add("Erro ao iniciar o envio NDI", "Error starting NDI sending", "Error al iniciar el envío NDI");
        Add("Verifique se o runtime NDI está na pasta do programa.", "Check that the NDI runtime is in the program folder.", "Revisa que el runtime de NDI esté en la carpeta del programa.");
        Add("Outro computador está conectado. Desconecte-o antes de liberar.", "Another computer is connected. Disconnect it before releasing.", "Otra computadora está conectada. Desconéctala antes de liberar.");
        Add("O receptor do IP autorizado ainda não está conectado.", "The receiver at the authorized IP is not connected yet.", "El receptor de la IP autorizada aún no está conectado.");

        Add("TELA VIRTUAL", "VIRTUAL DISPLAY", "PANTALLA VIRTUAL");
        Add("Verificando…", "Checking…", "Verificando…");
        Add("Instalar driver", "Install driver", "Instalar controlador");
        Add("Configurar tela virtual", "Configure virtual display", "Configurar pantalla virtual");
        Add("Driver não instalado", "Driver not installed", "Controlador no instalado");
        Add("Tela virtual ativada", "Virtual display enabled", "Pantalla virtual activada");
        Add("Tela virtual desativada", "Virtual display disabled", "Pantalla virtual desactivada");
        Add("Aparece quando a fonte for Janela. Usa a janela escolhida em Fonte.", "Appears when the source is Window. Uses the window chosen in Source.", "Aparece cuando la fuente sea Ventana. Usa la ventana elegida en Fuente.");
        Add("Enviar para a tela virtual", "Send to virtual display", "Enviar a la pantalla virtual");
        Add("Voltar para a tela principal", "Back to main screen", "Volver a la pantalla principal");
        Add("Voltar", "Back", "Volver");
        Add("Tela virtual", "Virtual display", "Pantalla virtual");
        Add("Driver instalado. Agora você pode ativar a tela virtual.", "Driver installed. You can now enable the virtual display.", "Controlador instalado. Ahora puedes activar la pantalla virtual.");
        Add("Reinicie o Windows para concluir a instalação da tela virtual.", "Restart Windows to finish installing the virtual display.", "Reinicia Windows para terminar de instalar la pantalla virtual.");
        Add("Não foi possível instalar a tela virtual. O motivo está registrado em:\n{0}", "The virtual display could not be installed. The reason was logged to:\n{0}", "No se pudo instalar la pantalla virtual. El motivo se registró en:\n{0}");
        Add("Não foi possível ativar a tela virtual. Os detalhes estão em:\n{0}", "The virtual display could not be enabled. Details are in:\n{0}", "No se pudo activar la pantalla virtual. Los detalles están en:\n{0}");
        Add("Não foi possível desativar a tela virtual. Os detalhes estão em:\n{0}", "The virtual display could not be disabled. Details are in:\n{0}", "No se pudo desactivar la pantalla virtual. Los detalles están en:\n{0}");
        Add("Remover o driver? A tela virtual deixará de aparecer para o Windows e para outros aplicativos.", "Remove the driver? The virtual display will no longer appear to Windows or other apps.", "¿Quitar el controlador? La pantalla virtual dejará de aparecer para Windows y otras apps.");
        Add("Driver removido.", "Driver removed.", "Controlador quitado.");
        Add("Ative a tela virtual antes de enviar a janela.", "Enable the virtual display before sending the window.", "Activa la pantalla virtual antes de enviar la ventana.");
        Add("COMO USAR", "HOW TO USE", "CÓMO USAR");
        Add("Escolha a fonte", "Choose the source", "Elige la fuente");
        Add("Selecione Monitor ou Janela e o item que será enviado. Use Atualizar se ele não aparecer.", "Select Monitor or Window and the item to send. Use Refresh if it doesn't appear.", "Selecciona Monitor o Ventana y el elemento que se enviará. Usa Actualizar si no aparece.");
        Add("Dê um nome à fonte", "Name the source", "Ponle un nombre a la fuente");
        Add("É o nome que aparece na lista de fontes NDI do receptor.", "This is the name shown in the receiver's NDI source list.", "Es el nombre que aparece en la lista de fuentes NDI del receptor.");
        Add("Escolha o modo de acesso", "Choose the access mode", "Elige el modo de acceso");
        Add("Modo rápido envia direto. Modo protegido envia só para o IP autorizado, depois que você clicar em Liberar imagem.", "Fast mode sends directly. Protected mode sends only to the authorized IP, after you click Release image.", "El modo rápido envía directamente. El modo protegido envía solo a la IP autorizada, después de hacer clic en Liberar imagen.");
        Add("Confira a privacidade", "Check privacy", "Revisa la privacidad");
        Add("WhatsApp e Telegram ficam bloqueados por padrão. Se um deles aparecer na tela, a imagem não é enviada.", "WhatsApp and Telegram are blocked by default. If one of them appears on screen, the image is not sent.", "WhatsApp y Telegram están bloqueados por defecto. Si uno aparece en pantalla, la imagen no se envía.");
        Add("Inicie a transmissão", "Start the transmission", "Inicia la transmisión");
        Add("O botão principal alterna entre Iniciar e Parar. Ocultar imagem envia tela preta sem parar o envio.", "The main button toggles between Start and Stop. Hide image sends a black screen without stopping the transmission.", "El botón principal alterna entre Iniciar y Detener. Ocultar imagen envía pantalla negra sin detener el envío.");
        Add("Tela virtual (opcional)", "Virtual display (optional)", "Pantalla virtual (opcional)");
        Add("Para apresentar com anotações: ative a tela virtual, escolha uma janela e clique em Enviar para a tela virtual. Para trazer de volta, use Voltar para a tela principal.", "To present with notes: enable the virtual display, choose a window and click Send to virtual display. To bring it back, use Back to main screen.", "Para presentar con notas: activa la pantalla virtual, elige una ventana y haz clic en Enviar a la pantalla virtual. Para traerla de vuelta, usa Volver a la pantalla principal.");
        Add("CONFIGURAR TELA VIRTUAL", "CONFIGURE VIRTUAL DISPLAY", "CONFIGURAR PANTALLA VIRTUAL");
        Add("Desativar a tela virtual ao sair do programa", "Disable the virtual display when quitting", "Desactivar la pantalla virtual al salir del programa");
        Add("Para sair de vez, use Sair no menu do ícone da bandeja. O X só esconde o programa.", "To quit for good, use Exit in the tray icon menu. The X only hides the program.", "Para salir del todo, usa Salir en el menú del icono de la bandeja. La X solo oculta el programa.");
        Add("Desmarcado: a tela continua ativa até o computador reiniciar.", "Unchecked: the display stays active until the computer restarts.", "Desmarcado: la pantalla sigue activa hasta que la computadora se reinicie.");
        Add("Ativar a tela virtual ao abrir o programa", "Enable the virtual display when opening the program", "Activar la pantalla virtual al abrir el programa");
        Add("Ativar tela virtual", "Enable virtual display", "Activar pantalla virtual");
        Add("Desativar tela virtual", "Disable virtual display", "Desactivar pantalla virtual");
        Add("Remover driver", "Remove driver", "Quitar controlador");
        Add("Depois de reiniciar o computador, a tela volta desativada. Para usar de novo, abra o programa e clique em Ativar tela virtual.", "After restarting the computer, the display comes back disabled. To use it again, open the program and click Enable virtual display.", "Después de reiniciar la computadora, la pantalla vuelve desactivada. Para usarla de nuevo, abre el programa y haz clic en Activar pantalla virtual.");

        Add("Envia a tela deste computador pela rede local, em NDI, para qualquer receptor compatível. O ZL Transmitter usa a tecnologia NDI®, sem parceria nem afiliação com a Vizrt NDI AB.", "Sends this computer's screen over the local network, via NDI, to any compatible receiver. ZL Transmitter uses NDI® technology, with no partnership or affiliation with Vizrt NDI AB.", "Envía la pantalla de esta computadora por la red local, con NDI, a cualquier receptor compatible. ZL Transmitter usa la tecnología NDI®, sin asociación ni afiliación con Vizrt NDI AB.");
        Add("Versão {0}", "Version {0}", "Versión {0}");
        Add("Atualizações", "Updates", "Actualizaciones");
        Add("Você está usando a versão {0}.", "You are using version {0}.", "Estás usando la versión {0}.");
        Add("Atualizar agora", "Update now", "Actualizar ahora");
        Add("Procurar atualização", "Check for updates", "Buscar actualización");
        Add("Procurando…", "Checking…", "Buscando…");
        Add("Procurar ao abrir o programa", "Check when opening the program", "Buscar al abrir el programa");
        Add("Só avisa; nada é instalado sem você mandar.", "Only notifies; nothing is installed without your approval.", "Solo avisa; no se instala nada sin tu permiso.");
        Add("Versão nova disponível: {0} (você está usando a {1}).", "New version available: {0} (you are using {1}).", "Nueva versión disponible: {0} (estás usando la {1}).");
        Add("Nova versão disponível: {0}. Veja em Sobre.", "New version available: {0}. See About.", "Nueva versión disponible: {0}. Consulta Acerca de.");
        Add("Você está na versão mais recente.", "You are on the latest version.", "Estás en la versión más reciente.");
        Add("Sem conexão com a internet. Conecte-se e tente de novo.", "No internet connection. Connect and try again.", "Sin conexión a internet. Conéctate e inténtalo de nuevo.");
        Add("Ainda não há versões publicadas para verificar.", "There are no published versions to check yet.", "Todavía no hay versiones publicadas para verificar.");
        Add("Não foi possível procurar agora. Tente de novo mais tarde.", "Could not check right now. Try again later.", "No se pudo buscar ahora. Inténtalo más tarde.");
        Add("Iniciar com o Windows", "Start with Windows", "Iniciar con Windows");
        Add("Abre direto na bandeja, sem mostrar a janela. A transmissão continua de onde parou.", "Opens straight to the tray, without showing the window. The transmission keeps going from where it stopped.", "Se abre directamente en la bandeja, sin mostrar la ventana. La transmisión continúa donde se detuvo.");
        Add("Apoiar o projeto", "Support the project", "Apoyar el proyecto");
        Add("Contribua pelo LivePix", "Contribute via LivePix", "Contribuye por LivePix");
        Add("Site", "Website", "Sitio");
        Add("Componentes usados", "Components used", "Componentes usados");
        Add("Licenças", "Licenses", "Licencias");
        Add("ZL Transmitter\n\nNDI® é uma tecnologia da Vizrt NDI AB, usada sob o SDK NDI. NDI® é uma marca registrada da Vizrt NDI AB. Este programa não tem parceria nem é afiliado à Vizrt NDI AB.\n\nTela virtual: VirtualDrivers Virtual-Display-Driver (MttVDD), licença MIT.\n\nO NDI Runtime não vem com o programa: ele é instalado à parte, pelo link oficial da Vizrt NDI AB.", "ZL Transmitter\n\nNDI® is a technology of Vizrt NDI AB, used under the NDI SDK. NDI® is a registered trademark of Vizrt NDI AB. This program has no partnership with and is not affiliated with Vizrt NDI AB.\n\nVirtual display: VirtualDrivers Virtual-Display-Driver (MttVDD), MIT license.\n\nThe NDI Runtime does not come with the program: it is installed separately, from the official Vizrt NDI AB link.", "ZL Transmitter\n\nNDI® es una tecnología de Vizrt NDI AB, usada bajo el SDK de NDI. NDI® es una marca registrada de Vizrt NDI AB. Este programa no tiene asociación ni es afiliado de Vizrt NDI AB.\n\nPantalla virtual: VirtualDrivers Virtual-Display-Driver (MttVDD), licencia MIT.\n\nEl NDI Runtime no viene con el programa: se instala por separado, desde el enlace oficial de Vizrt NDI AB.");
        Add("Licenças", "Licenses", "Licencias");
        Add("Um produto 1Byte Labs", "A 1Byte Labs product", "Un producto de 1Byte Labs");

        Add("NDI Runtime não encontrado", "NDI Runtime not found", "NDI Runtime no encontrado");
        Add("Instale o NDI Runtime (gratuito) para transmitir.", "Install the NDI Runtime (free) to transmit.", "Instala el NDI Runtime (gratuito) para transmitir.");
        Add("Para transmitir, instale o NDI Runtime (gratuito). Ver o passo a passo no GitHub?", "To transmit, install the NDI Runtime (free). See the step-by-step guide on GitHub?", "Para transmitir, instala el NDI Runtime (gratuito). ¿Ver el paso a paso en GitHub?");
        Add("Erro ao iniciar o envio NDI", "Error starting NDI sending", "Error al iniciar el envío NDI");
        Add("Verifique se o NDI Runtime está instalado e tente de novo.", "Check that the NDI Runtime is installed and try again.", "Revisa que el NDI Runtime esté instalado e inténtalo de nuevo.");
        Add("Mostrar", "Show", "Mostrar");
        Add("Ocultar", "Hide", "Ocultar");
        Add("Sair", "Exit", "Salir");

        Add("Não foi possível alterar a inicialização", "Could not change the startup setting", "No se pudo cambiar el inicio automático");
        Add("Tente de novo ou verifique as permissões do Windows.", "Try again or check the Windows permissions.", "Vuelve a intentarlo o revisa los permisos de Windows.");

        Add("Privacidade manual · imagem oculta", "Manual privacy · image hidden", "Privacidad manual · imagen oculta");
        Add("A imagem não está sendo enviada.", "The image is not being sent.", "La imagen no se está enviando.");
        Add("Transmitindo", "Transmitting", "Transmitiendo");
        Add("Conteúdo protegido", "Protected content", "Contenido protegido");
        Add("Um app privado está aberto no monitor. Envio bloqueado.", "A private app is open on the monitor. Sending blocked.", "Una app privada está abierta en el monitor. Envío bloqueado.");
        Add("Bloqueada · outro IP conectado", "Blocked · another IP connected", "Bloqueada · otra IP conectada");
        Add("Aguardando o IP autorizado", "Waiting for the authorized IP", "Esperando la IP autorizada");
        Add("Aguardando liberação", "Waiting for release", "Esperando liberación");
        Add("Outro computador tentou receber. Remova-o e clique em Liberar imagem.", "Another computer tried to receive. Remove it and click Release image.", "Otra computadora intentó recibir. Quítala y haz clic en Liberar imagen.");
        Add("Conecte o receptor do IP {0}.", "Connect the receiver at IP {0}.", "Conecta el receptor de la IP {0}.");
        Add("Clique em Liberar imagem para enviar.", "Click Release image to send.", "Haz clic en Liberar imagen para enviar.");
        Add("{0} receptor(es) conectado(s).", "{0} receiver(s) connected.", "{0} receptor(es) conectado(s).");
        Add("Ativa · sem receptor.", "Active · no receiver.", "Activa · sin receptor.");
        Add("Fonte indisponível", "Source unavailable", "Fuente no disponible");
        Add("A janela ou o monitor escolhido não está mais disponível.", "The chosen window or monitor is no longer available.", "La ventana o el monitor elegido ya no está disponible.");
        Add("Tela bloqueada", "Screen locked", "Pantalla bloqueada");
        Add("Conteúdo protegido. O envio está pausado.", "Protected content. Sending is paused.", "Contenido protegido. El envío está en pausa.");
    }

    private static void Add(string pt, string en, string es) => Map[pt] = (en, es);

    // Texto no idioma atual. O português é o original, então volta o próprio texto quando não há tradução.
    public static string T(string pt, params object[] args)
    {
        var text = pt;
        if (Lang == "en" && Map.TryGetValue(pt, out var t)) text = t.En;
        else if (Lang == "es" && Map.TryGetValue(pt, out var u)) text = u.Es;
        return args.Length == 0 ? text : string.Format(text, args);
    }
}
