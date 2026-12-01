using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

/// <summary>
/// Cadastro de pessoas. Todas as operações são restritas às pessoas do usuário logado.
/// </summary>
public interface IPessoaService
{
    Task<Pessoa> CriarAsync(int usuarioId, Pessoa pessoa);
    Task<List<Pessoa>> ListarTodasAsync(int usuarioId);
    Task<Pessoa?> ObterPorIdAsync(int usuarioId, int id);
    Task<bool> ExcluirAsync(int usuarioId, int id);
}

public class PessoaService : IPessoaService
{
    private readonly AppDbContext _db;

    public PessoaService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Pessoa> CriarAsync(int usuarioId, Pessoa pessoa)
    {
        pessoa.Id = 0; // o Id é sempre gerado pelo banco
        pessoa.Nome = pessoa.Nome.Trim();
        pessoa.UsuarioId = usuarioId;
        _db.Pessoas.Add(pessoa);
        await _db.SaveChangesAsync();
        return pessoa;
    }

    public async Task<List<Pessoa>> ListarTodasAsync(int usuarioId)
    {
        return await _db.Pessoas
            .Where(p => p.UsuarioId == usuarioId)
            .OrderBy(p => p.Nome)
            .ToListAsync();
    }

    public async Task<Pessoa?> ObterPorIdAsync(int usuarioId, int id)
    {
        return await _db.Pessoas.FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);
    }

    public async Task<bool> ExcluirAsync(int usuarioId, int id)
    {
        var pessoa = await ObterPorIdAsync(usuarioId, id);
        if (pessoa == null) return false;

        // As transações da pessoa são removidas em cascata (configurado no AppDbContext)
        _db.Pessoas.Remove(pessoa);
        await _db.SaveChangesAsync();
        return true;
    }
}
