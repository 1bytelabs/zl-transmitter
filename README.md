<p align="center"><img src="assets/capa.png" alt="ZL Transmitter — 1Byte Labs" width="100%" /></p>

# ZL Transmitter

Envia a tela deste computador pela rede local, em NDI, para qualquer receptor compatível. Ideal para levar a imagem para o OBS ou outro programa de outra máquina.

Aplicativo da [1Byte Labs](https://github.com/1bytelabs). Gratuito e de código aberto, licença MIT.

**[Baixar o instalador](https://github.com/1bytelabs/zl-transmitter/releases/latest)** · [Apoiar o projeto](https://livepix.gg/1bytelabs) · [1bytelabs.com.br](https://1bytelabs.com.br)

## O que faz
- Envio da tela inteira (monitor) ou de uma janela escolhida
- Modo rápido e modo protegido, que envia só para o IP autorizado depois que você liberar
- Bloqueio automático da imagem quando WhatsApp ou Telegram aparecem na tela de envio (com permissão opcional)
- Envio do áudio deste computador, com a saída de áudio escolhida
- Tela virtual: uma tela extra do Windows, para apresentar com anotações
- Fica na bandeja do Windows, com a opção de iniciar com o Windows
- Português, inglês e espanhol

## Instalação
1. Instale o **NDI Runtime** (gratuito), pelo [link oficial da Vizrt NDI AB](https://ndi.link/NDIRedistV6). Ele é necessário para transmitir e não vem com o ZL Transmitter.
2. Baixe o **ZLTransmitter-Setup** da [última versão](https://github.com/1bytelabs/zl-transmitter/releases/latest).
3. Execute o instalador e aceite o pedido de administrador do Windows.
4. Abra o ZL Transmitter pelo atalho do menu Iniciar ou da área de trabalho.

Para atualizar, abra o programa e use **Sobre → Procurar atualização**. O programa só avisa e leva você à página da versão nova; nada é instalado sem você mandar.

O botão de fechar (X) só esconde o programa na bandeja. Para sair de vez, use **Sair** no menu do ícone da bandeja.

## Tela virtual
A tela virtual usa o driver [Virtual-Display-Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver) (MttVDD, licença MIT), incluído no instalador. Na aba **Configurar tela virtual** você ativa, desativa ou remove o driver, e escolhe se a tela é desativada ao sair do programa. Depois de reiniciar o computador, a tela volta desativada.

## ZL Receiver
O **ZL Receiver** é o programa que recebe uma fonte NDI da rede local e mostra em tela cheia em um telão, projetor ou outra tela. Útil quando o lugar não tem um programa de apresentação, como ProPresenter ou Rolirix.

Ele fica na mesma [release](https://github.com/1bytelabs/zl-transmitter/releases/latest) do ZL Transmitter, com o instalador `ZLReceiver-Setup`. Também precisa do NDI Runtime; se faltar, o programa avisa ao abrir e mostra o botão para essa página.

Recursos: lista de fontes NDI da rede local, exibição em tela cheia no monitor escolhido com áudio, recorte ou mudança de formato da imagem (com opção de achatar), zoom e volume na prévia, e português, inglês e espanhol.

## Requisitos
Windows 10 ou 11, 64 bits, e o [NDI Runtime](https://ndi.link/NDIRedistV6) instalado.

O instalador ainda não tem assinatura digital do editor: o Windows pode mostrar o aviso de editor desconhecido.

## Limitações conhecidas
- No modo protegido, o programa só detecta a conexão do IP autorizado; não bloqueia o firewall.
- O áudio enviado é o da saída de áudio escolhida como um todo, não de um programa específico.

## Compilar
Precisa do SDK do .NET 8 e, para o instalador, do Inno Setup 6.

```powershell
dotnet publish app\ZLTransmitter.csproj -c Release -r win-x64 --self-contained false -o app\publish
```

O instalador é gerado pelo `installer\zl-transmitter.iss` no Inno Setup 6.

## Aviso sobre NDI
NDI® é uma tecnologia da Vizrt NDI AB, usada sob o SDK NDI. NDI® é uma marca registrada da Vizrt NDI AB. Este programa não tem parceria nem é afiliado à Vizrt NDI AB.

## Licença
[MIT](LICENSE). Os componentes de terceiros mantêm as próprias licenças, listados em [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Nome e logo
O nome "ZL Transmitter", a logo ZT, o nome "ZL Receiver", a logo ZR e a marca 1Byte Labs pertencem à 1Byte Labs e **não fazem parte da licença MIT**. O código pode ser usado, modificado e distribuído conforme a licença, mas uma versão modificada precisa usar outro nome e outra logo, sem dar a entender que é oficial. Compartilhar o instalador oficial, sem alterações, é permitido.
