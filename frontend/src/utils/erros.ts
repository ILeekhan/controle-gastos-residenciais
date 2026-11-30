/** Extrai uma mensagem legível de um erro do axios/API. */
export function mensagemDeErro(err: any, padrao: string): string {
  if (!err?.response) {
    return 'Não foi possível conectar ao servidor. Verifique se a API está em execução.';
  }
  const dados = err.response.data;
  if (typeof dados === 'string' && dados.trim()) {
    return dados.replace(/[{}"']/g, '').replace(/mensagem:/i, '').trim();
  }
  return dados?.mensagem || dados?.Mensagem || dados?.erros?.[0] || padrao;
}
