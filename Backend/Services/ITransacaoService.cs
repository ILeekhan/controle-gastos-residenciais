using Backend.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Backend.Services;

/// <summary>
/// Cadastro de transações. Todas as operações são restritas às transações das pessoas do usuário logado.
/// </summary>
public interface ITransacaoService
{
    Task<List<Transacao>> ListarTodasAsync(int usuarioId);
    Task<Transacao?> ObterPorIdAsync(int usuarioId, int id);
    Task<Transacao> CriarAsync(Transacao transacao);
    Task<bool> ExcluirAsync(int usuarioId, int id);
}
