<img src="assets/logo.png" width="88" alt="Logo do Nocturnal">

# Nocturnal

Uma alternativa open source ao Internet Download Manager (IDM) para Windows, com interface escura consistente, sem período de avaliação. Baixa arquivos, organiza a fila, permite baixar vídeos em MP4 ou extrair áudio em MP3, recortar vídeos e converter mídia.

![Nocturnal](docs/desktop.png)

## Como usar

Clique em **Adicionar**, cole o endereço e escolha entre arquivo original, vídeo MP4 ou áudio MP3. Para mídia, selecione a resolução ou a qualidade do áudio e confirme onde salvar.

O nome sugerido usa o título original do vídeo ou o nome informado pelo servidor. Você pode editar na janela Salvar. Clipes incluem o intervalo no nome e arquivos repetidos recebem um número, sem sobrescrever os existentes. Se o título não estiver disponível, o nome será baseado no link. Arquivos já baixados não são renomeados.

Os novos downloads são separados em pastas por tipo: Música, Vídeos, Documentos, Compactados, Programas e Outros. Você pode mudar o destino na hora de salvar.

A janela de progresso abre ao iniciar o download. Nela, dá para pausar, continuar, limitar a velocidade e ver os detalhes das conexões. Em **Opções**, você escolhe quantos downloads podem rodar ao mesmo tempo. A retomada depende do suporte do servidor.

Para salvar apenas um momento, escolha **Vídeo MP4** ou **Áudio MP3**, marque **Baixar somente um trecho** e informe **Início** e **Fim**. Por exemplo, `01:20` até `01:50` gera um clipe de 30 segundos. Os tempos podem ser em segundos, `MM:SS` ou `HH:MM:SS`. O recorte depende do site e é indicado para vídeos gravados.

## Recortar um vídeo do computador

Abra a aba **Recortar vídeo** e escolha ou arraste um vídeo já baixado. Use a prévia e a linha do tempo para marcar **Início** e **Fim**, ou digite os tempos. Clique em **Salvar trecho** para gerar um novo MP4, preservando o original. O destino sugerido é a pasta `Clipes` ao lado do arquivo original. Também dá para usar **Recortar arquivo…** no botão direito de um download concluído.

O recorte usa FFmpeg e ffprobe. A reprodução da prévia depende do suporte do Windows ao formato; quando não estiver disponível, a linha do tempo mostra quadros do vídeo.

## Conversor de vídeo e áudio

Abra **Ferramentas → Converter vídeo e áudio**, clique em **Converter** na barra ou use **Ctrl+K**. Escolha um arquivo do computador, o formato e onde salvar. Também dá para clicar com o botão direito em um download concluído e escolher **Converter arquivo…**.

Os formatos de saída são MP4, MKV, WebM, MP3, M4A, WAV, FLAC e OGG. É possível ajustar a qualidade e reduzir a resolução dos vídeos. O original é preservado e o resultado vai, por padrão, para a pasta `Convertidos`. O conversor usa FFmpeg e ffprobe da pasta `tools`.

## Instalação

Para instalar pela primeira vez, reparar ou atualizar, baixe **Nocturnal-0.35.exe** na [página de lançamentos](https://github.com/yuri434/nocturnal/releases/latest), feche o Nocturnal (se estiver aberto) e execute o instalador. Ele instala em `%LOCALAPPDATA%\Programs\Nocturnal`, cria atalhos na Área de Trabalho e no Menu Iniciar, registra a integração com a extensão e abre o programa ao fim. Funciona mesmo sem instalação anterior ou se `Nocturnal.exe` tiver sido removido, cria um backup antes de substituir o aplicativo e preserva a fila e as ferramentas existentes. Se algo der errado, ele mostra o motivo na tela e registra os detalhes em `%LOCALAPPDATA%\Nocturnal\install.log`.

Na janela principal, o botão **Atualizar** atualiza dentro do próprio Nocturnal: ele verifica a versão mais recente no GitHub, baixa o atualizador com progresso, confere o tamanho e o SHA256 publicado e pergunta "Atualizar agora?". Ao confirmar, o Nocturnal fecha, instala a versão nova preservando fila e ferramentas e reabre sozinho.

No Windows 10 ou 11, com .NET Framework 4.8 instalado, abra o PowerShell na pasta do projeto e execute:

```powershell
.\scripts\build.ps1
.\scripts\install.ps1
```

O primeiro comando compila o aplicativo. O segundo instala o Nocturnal, cria os atalhos e configura a integração com a extensão. Feche o aplicativo antes de atualizar.

### Vídeos e MP3

Na primeira vez que você baixar vídeo/MP3, converter ou recortar, o Nocturnal oferece baixar automaticamente as ferramentas abaixo para a pasta `tools`, ao lado de `Nocturnal.exe`, direto das fontes oficiais no GitHub. Você também pode baixar ou atualizar quando quiser em **Opções → Baixar/atualizar ferramentas**. Se preferir, coloque os executáveis manualmente na pasta `tools`:

- `yt-dlp.exe` — [yt-dlp](https://github.com/yt-dlp/yt-dlp)
- `ffmpeg.exe` e `ffprobe.exe` — [FFmpeg Builds](https://github.com/yt-dlp/FFmpeg-Builds)
- `deno.exe` — [Deno](https://github.com/denoland/deno)

O `deno.exe` é o runtime JavaScript que o yt-dlp exige para o YouTube e outros sites; ele entra no download automático das ferramentas e é passado ao yt-dlp com `--js-runtimes`.

Se um site bloquear com "confirme que você não é um robô" ou pedir login, ative em **Opções** a opção **Usar login do navegador para sites que pedem verificação** e escolha o navegador (Chrome, Edge, Firefox, Brave ou Opera) onde você já está logado. A opção vem desligada; nenhum cookie é guardado pelo Nocturnal. Com o Chrome escolhido, feche-o completamente antes de baixar (aberto, ele trava o arquivo de cookies e o download falha); o Nocturnal avisa quando detecta o Chrome aberto. Firefox e Edge são alternativas, e o Firefox costuma funcionar mesmo aberto. Para baixar arquivos comuns por HTTP/HTTPS, elas não são necessárias.

## Extensão para Firefox

A extensão adiciona **Baixar com Nocturnal** ao menu do botão direito de links, vídeos e áudios. Depois de escolher essa opção, clique em **Abrir no Nocturnal** e confirme a abertura no Firefox.

Para testar a extensão:

1. Abra `about:debugging` no Firefox e entre em **Este Firefox**.
2. Clique em **Carregar extensão temporária**.
3. Escolha o arquivo `extension-firefox/manifest.json`.

Essa instalação dura até o navegador ser reiniciado. A instalação permanente exige uma versão assinada pela Mozilla.

## Como foi feito

O aplicativo foi escrito em **C# com Windows Forms**. O motor de arquivos usa HTTP/HTTPS e divide o download em até oito conexões quando o servidor permite. A fila é salva localmente.

Vídeos e áudio usam **yt-dlp e FFmpeg**, com **Deno** para os sites que precisam de execução de JavaScript. As resoluções disponíveis dependem da origem; alguns sites e links que exigem login podem não funcionar.

A extensão foi feita em **JavaScript, HTML e CSS** e conversa com o aplicativo pelo protocolo `nocturnal://`.

## Licença

O código está sob a [licença MIT](LICENSE). A foto usada na marca não está incluída nessa licença. As ferramentas externas seguem suas [próprias licenças](THIRD-PARTY.md).

