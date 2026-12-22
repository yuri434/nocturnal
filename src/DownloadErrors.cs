using System;
using System.Net;
using System.Net.Http;
using System.IO;
public class RangeRejectedException:Exception{public RangeRejectedException():base("O servidor rejeitou o intervalo solicitado.") {}}
public static class DownloadErrors {
 public static string Describe(Exception error,bool media){string detail=error.Message;for(Exception inner=error.InnerException;inner!=null;inner=inner.InnerException)if(!detail.Contains(inner.Message))detail+="\n"+inner.Message;
 if(error is HttpRequestException)return "Não foi possível concluir a conexão HTTP.\n"+detail+"\nVerifique o link e tente novamente. Links temporários ou que exigem a sessão do navegador podem não funcionar fora dele.";
 if(error is UnauthorizedAccessException)return "O Windows não permitiu gravar na pasta escolhida. Escolha outra pasta.\n"+detail;
 if(error is IOException)return "Falha ao ler a conexão ou gravar o arquivo. Verifique a conexão, espaço em disco e a pasta de destino.\n"+detail;
 if(media){
  string lower=detail.ToLowerInvariant();
  if(lower.Contains("not a bot")||lower.Contains("sign in to confirm")||lower.Contains("login required")||lower.Contains("please log in")||lower.Contains("requires authentication")||lower.Contains("confirm your age"))
   return (BrowserLogin.Enabled
    ? "O site pediu verificação de login mesmo usando a sessão do "+BrowserLogin.DisplayName(BrowserLogin.Load())+". Abra esse navegador, confirme que você está logado no site (e que o vídeo abre nele), feche o navegador e tente de novo. Se continuar, aguarde alguns minutos: o bloqueio costuma ser temporário."
    : "O site bloqueou o download pedindo verificação (\"confirme que você não é um robô\"). Para resolver: ative em Opções a opção \"Usar login do navegador para sites que pedem verificação\", escolha o navegador onde você já está logado no site, e tente de novo.")
    +"\n\nDetalhe técnico:\n"+detail;
  // "Could not copy Chrome cookie database": o yt-dlp não copia o banco de
  // cookies enquanto o Chrome está aberto (arquivo travado). Detectar
  // "cookie" no singular também — era esse o furo que deixava o erro cru.
  if(lower.Contains("cookie")&&(lower.Contains("could not")||lower.Contains("failed")||lower.Contains("unable")||lower.Contains("decrypt")||lower.Contains("dpapi")||lower.Contains("copy")))
   return "Não foi possível ler a sessão do "+BrowserLogin.DisplayName(BrowserLogin.Load())+" porque o navegador está aberto e trava o arquivo de cookies.\n\nPara resolver, escolha uma opção:\n1) Feche o navegador completamente (todas as janelas) e tente de novo; ou\n2) Troque para Firefox ou Edge em Opções → Usar login do navegador (o Firefox costuma funcionar mesmo aberto), confirmando que está logado no site nele.\n\nDetalhe técnico:\n"+detail;
  if(lower.Contains("javascript runtime")||lower.Contains("js-runtimes")||lower.Contains("no supported javascript"))
   return "Falta o runtime JavaScript (deno.exe) que o site exige. Baixe em Opções → Baixar/atualizar ferramentas e tente de novo.\n\nDetalhe técnico:\n"+detail;
 }
 return detail;
 }
 public static void EnsureSuccess(HttpResponseMessage response){if(response.IsSuccessStatusCode)return;int code=(int)response.StatusCode;string reason=code==401||code==403?"O site recusou o acesso. O link pode exigir login, sessão do navegador ou ter expirado.":code==404?"O arquivo não foi encontrado. Copie novamente o link direto.":code==429?"O servidor limitou as requisições. Aguarde e tente novamente.":code>=500?"O servidor está indisponível. Tente novamente mais tarde.":"O servidor não aceitou a solicitação.";throw new Exception("HTTP "+code+": "+reason);}
}
