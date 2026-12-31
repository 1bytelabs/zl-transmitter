namespace ZLReceiver.Services;

// Textos do programa em três idiomas. A chave é o texto em português (idioma original).
// T("texto", args) devolve o texto no idioma atual, com {0}, {1}... substituídos por args.
public static class Loc
{
    public static string Lang { get; set; } = "pt";

    private static readonly Dictionary<string, (string En, string Es)> Map = new();

    static Loc()
    {
        Add("Recepção NDI", "NDI reception", "Recepción NDI");
        Add("Apoiar projeto", "Support project", "Apoyar proyecto");
        Add("Como usar", "How to use", "Cómo usar");
        Add("Sobre", "About", "Acerca de");
        Add("Tema escuro", "Dark theme", "Tema oscuro");
        Add("Tema claro", "Light theme", "Tema claro");
        Add("Seguir o Windows", "Follow Windows", "Seguir Windows");

        Add("NDI Runtime não encontrado", "NDI Runtime not found", "NDI Runtime no encontrado");
        Add("Instale o NDI Runtime (gratuito) para receber.", "Install the NDI Runtime (free) to receive.", "Instala el NDI Runtime (gratuito) para recibir.");
        Add("Ver como instalar", "See how to install", "Ver cómo instalar");
        Add("Para receber, instale o NDI Runtime (gratuito). Ver o passo a passo no GitHub?", "To receive, install the NDI Runtime (free). See the step-by-step guide on GitHub?", "Para recibir, instala el NDI Runtime (gratuito). ¿Ver el paso a paso en GitHub?");

        Add("Prévia", "Preview", "Vista previa");
        Add("Selecione uma fonte NDI para iniciar", "Select an NDI source to start", "Selecciona una fuente NDI para empezar");
        Add("Sinal interrompido · reconectando…", "Signal lost · reconnecting…", "Señal interrumpida · reconectando…");
        Add("Conexão", "Connection", "Conexión");
        Add("Fonte NDI", "NDI source", "Fuente NDI");
        Add("Nenhuma fonte NDI disponível", "No NDI source available", "Ninguna fuente NDI disponible");
        Add("Procurando fontes na rede local", "Looking for sources on the local network", "Buscando fuentes en la red local");
        Add("Atualizar", "Refresh", "Actualizar");
        Add("Conectar", "Connect", "Conectar");
        Add("Desconectar", "Disconnect", "Desconectar");
        Add("Saída para o telão", "Output to the screen", "Salida a la pantalla");
        Add("Monitor de saída", "Output monitor", "Monitor de salida");
        Add("Reproduzir áudio", "Play audio", "Reproducir audio");
        Add("Exibir telão", "Show on screen", "Mostrar en pantalla");
        Add("Fechar telão", "Close screen", "Cerrar pantalla");
        Add("Pressione Esc para sair da tela cheia.", "Press Esc to leave full screen.", "Pulsa Esc para salir de pantalla completa.");

        Add("Desconectado", "Disconnected", "Desconectado");
        Add("Conectando", "Connecting", "Conectando");
        Add("Conectado", "Connected", "Conectado");
        Add("Pronto para receber", "Ready to receive", "Listo para recibir");
        Add("Inicializando…", "Starting…", "Iniciando…");
        Add("Sinal interrompido", "Signal lost", "Señal interrumpida");
        Add("Aguardando o primeiro quadro", "Waiting for the first frame", "Esperando el primer cuadro");
        Add("Falha ao conectar", "Connection failed", "Error al conectar");
        Add("Fonte encontrada", "Source found", "Fuente encontrada");

        Add("COMO USAR", "HOW TO USE", "CÓMO USAR");
        Add("Instale o NDI Runtime", "Install the NDI Runtime", "Instala el NDI Runtime");
        Add("Abra a página da última versão no GitHub e baixe o NDI Runtime gratuito. Ele é necessário para receber.", "Open the latest release page on GitHub and download the free NDI Runtime. It is required to receive.", "Abre la página de la última versión en GitHub y descarga el NDI Runtime gratuito. Es necesario para recibir.");
        Add("Abra o transmissor", "Open the transmitter", "Abre el transmisor");
        Add("No outro computador, abra o ZL Transmitter e inicie a transmissão.", "On the other computer, open ZL Transmitter and start the transmission.", "En la otra computadora, abre ZL Transmitter e inicia la transmisión.");
        Add("Escolha a fonte", "Choose the source", "Elige la fuente");
        Add("Clique em Atualizar e aguarde a fonte aparecer. Selecione e clique em Conectar.", "Click Refresh and wait for the source to appear. Select it and click Connect.", "Haz clic en Actualizar y espera a que aparezca la fuente. Selecciónala y haz clic en Conectar.");
        Add("Exiba no telão", "Show on the screen", "Muestra en la pantalla");
        Add("Escolha o monitor de saída e clique em Exibir telão. Para sair, pressione Esc.", "Choose the output monitor and click Show on screen. To leave, press Esc.", "Elige el monitor de salida y haz clic en Mostrar en pantalla. Para salir, pulsa Esc.");
        Add("Os dois computadores precisam estar na mesma rede local. Para o primeiro teste, prefira cabo de rede.", "Both computers must be on the same local network. For the first test, prefer a network cable.", "Las dos computadoras deben estar en la misma red local. Para la primera prueba, usa cable de red.");
        Add("Voltar", "Back", "Volver");

        Add("Versão {0}", "Version {0}", "Versión {0}");
        Add("Envia e recebe a imagem por NDI na rede local. Gratuito e de código aberto.", "Receives the NDI picture over the local network. Free and open source.", "Recibe la imagen por NDI en la red local. Gratuito y de código abierto.");
        Add("NDI® é uma marca registrada da Vizrt NDI AB. Este programa não tem parceria nem é afiliado à Vizrt NDI AB.", "NDI® is a registered trademark of Vizrt NDI AB. This program has no partnership with and is not affiliated with Vizrt NDI AB.", "NDI® es una marca registrada de Vizrt NDI AB. Este programa no tiene asociación ni es afiliado de Vizrt NDI AB.");
        Add("Site", "Website", "Sitio");
        Add("Apoiar o projeto", "Support the project", "Apoyar el proyecto");
        Add("Contribua pelo LivePix", "Contribute via LivePix", "Contribuye por LivePix");
        Add("Licenças", "Licenses", "Licencias");
        Add("Um produto 1Byte Labs", "A 1Byte Labs product", "Un producto de 1Byte Labs");

        Add("Recebe a imagem por NDI na rede local e mostra em tela cheia no telão. Gratuito e de código aberto.", "Receives the NDI picture over the local network and shows it full screen on the output. Free and open source.", "Recibe la imagen por NDI en la red local y la muestra a pantalla completa en la salida. Gratuito y de código abierto.");
        Add("Nível de áudio", "Audio level", "Nivel de audio");
        Add("Chegando áudio", "Receiving audio", "Llegando audio");
        Add("Sem áudio", "No audio", "Sin audio");
        Add("Recorte", "Crop", "Recorte");
        Add("Esquerda", "Left", "Izquierda");
        Add("Direita", "Right", "Derecha");
        Add("Topo", "Top", "Arriba");
        Add("Base", "Bottom", "Abajo");
        Add("Restaurar recorte", "Reset crop", "Restaurar recorte");
        Add("Cortar partes", "Cut parts", "Recortar partes");
        Add("Mudar formato", "Change format", "Cambiar formato");
        Add("Formato da saída", "Output format", "Formato de salida");
        Add("Atualizações", "Updates", "Actualizaciones");
        Add("Você está usando a versão {0}.", "You are using version {0}.", "Estás usando la versión {0}.");
        Add("Procurar atualização", "Check for update", "Buscar actualización");
        Add("Procurar ao abrir o programa", "Check when the program opens", "Buscar al abrir el programa");
        Add("Só avisa; nada é instalado sem você mandar.", "It only notifies you; nothing is installed without your approval.", "Solo avisa; no se instala nada sin tu permiso.");
        Add("Contribua pelo LivePix", "Contribute via LivePix", "Contribuye por LivePix");
        Add("Componentes usados", "Components used", "Componentes usados");
        Add("Manter proporção", "Keep proportion", "Mantener proporción");
        Add("Achatar", "Stretch", "Estirar");
        Add("Recortar", "Crop", "Recortar");
        Add("Achatar imagem", "Stretch image", "Estirar imagen");
        Add("Desligado: mantém a proporção, com faixas pretas. Ligado: estica para preencher.", "Off: keeps proportion, with black bars. On: stretches to fill.", "Apagado: mantiene la proporción, con franjas negras. Encendido: estira para llenar.");
        Add("Formato do telão", "Display format", "Formato de la pantalla");
        Add("Manual", "Manual", "Manual");
        Add("Zoom", "Zoom", "Zoom");
        Add("Restaurar", "Reset", "Restablecer");
        Add("Volume", "Volume", "Volumen");
        Add("Saída", "Output", "Salida");
        Add("Erro ao exibir na tela", "Error showing on screen", "Error al mostrar en pantalla");
        Add("Não foi possível conectar à fonte escolhida.", "Could not connect to the chosen source.", "No se pudo conectar a la fuente elegida.");
    }

    private static void Add(string pt, string en, string es) => Map[pt] = (en, es);

    // Texto no idioma atual. Sem tradução, volta o próprio português.
    public static string T(string pt, params object[] args)
    {
        var text = pt;
        if (Lang == "en" && Map.TryGetValue(pt, out var t)) text = t.En;
        else if (Lang == "es" && Map.TryGetValue(pt, out var u)) text = u.Es;
        return args.Length == 0 ? text : string.Format(text, args);
    }
}
