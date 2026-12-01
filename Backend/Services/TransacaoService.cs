using Backend.Models;
using Backend.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Backend.Services;

public class TransacaoService : ITransacaoService
{
    private readonly AppDbContext _context;

    public TransacaoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Transacao>> ListarTodasAsync(int usuarioId)
    {
        // Inclui os dados da pessoa na consulta
        return await _context.Transacoes
            .Include(t => t.Pessoa)
            .Where(t => t.Pessoa!.UsuarioId == usuarioId)
            .OrderByDescending(t => t.Id)
            .ToListAsync();
    }

    public async Task<Transacao?> ObterPorIdAsync(int usuarioId, int id)
    {
        return await _context.Transacoes
            .Include(t => t.Pessoa)
            .FirstOrDefaultAsync(t => t.Id == id && t.Pessoa!.UsuarioId == usuarioId);
    }

    public async Task<Transacao> CriarAsync(Transacao transacao)
    {
        transacao.Id = 0; // o Id é sempre gerado pelo banco
        transacao.DataHora = DateTime.UtcNow;
        _context.Transacoes.Add(transacao);
        await _context.SaveChangesAsync();
        return transacao;
    }

    public async Task<bool> ExcluirAsync(int usuarioId, int id)
    {
        var transacao = await ObterPorIdAsync(usuarioId, id);
        if (transacao == null)
            return false;

        _context.Transacoes.Remove(transacao);
        await _context.SaveChangesAsync();
        return true;
    }
}
