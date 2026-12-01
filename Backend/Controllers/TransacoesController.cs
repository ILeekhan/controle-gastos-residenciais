using Backend.Services;
using Backend.Models;
using Backend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TransacoesController : ControllerBase
{
    private readonly ITransacaoService _service;
    private readonly IPessoaService _pessoaService; // usado para verificar dados da pessoa

    // Construtor com injeção de dependência
    public TransacoesController(ITransacaoService service, IPessoaService pessoaService)
    {
        _service = service;
        _pessoaService = pessoaService;
    }

    /// <summary>
    /// Retorna o resumo financeiro: totais por pessoa e total geral
    /// </summary>
    [HttpGet("totais")]
    public async Task<IActionResult> ObterTotais()
    {
        var usuarioId = User.ObterUsuarioId();
        var lista = await _service.ListarTodasAsync(usuarioId);
        var pessoas = await _pessoaService.ListarTodasAsync(usuarioId);

        // Cálculo dos valores gerais
        var totalReceitas = lista.Where(t => t.Tipo == 0).Sum(t => t.Valor);
        var totalDespesas = lista.Where(t => t.Tipo == 1).Sum(t => t.Valor);
        var saldoLiquido = totalReceitas - totalDespesas;

        // Cálculo dos valores por pessoa (inclui pessoas que ainda não têm transações, com totais zerados)
        var porPessoa = pessoas
            .Select(p =>
            {
                var daPessoa = lista.Where(t => t.PessoaId == p.Id).ToList();
                var receitas = daPessoa.Where(t => t.Tipo == 0).Sum(t => t.Valor);
                var despesas = daPessoa.Where(t => t.Tipo == 1).Sum(t => t.Valor);
                return new
                {
                    pessoaId = p.Id,
                    nome = p.Nome,
                    idade = p.Idade,
                    totalReceitas = receitas,
                    totalDespesas = despesas,
                    saldo = receitas - despesas
                };
            })
            .ToList();

        return Ok(new
        {
            porPessoa = porPessoa,
            geral = new
            {
                totalReceitas = totalReceitas,
                totalDespesas = totalDespesas,
                saldoLiquido = saldoLiquido
            }
        });
    }

    /// <summary>
    /// Lista todas as transações cadastradas
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ListarTodas()
    {
        var lista = await _service.ListarTodasAsync(User.ObterUsuarioId());

        var resultado = lista.Select(t => new
        {
            id = t.Id,
            descricao = t.Descricao,
            valor = t.Valor,
            tipo = t.Tipo,
            pessoaId = t.PessoaId,
            nomePessoa = t.Pessoa?.Nome ?? string.Empty
        }).ToList();

        return Ok(resultado);
    }

    /// <summary>
    /// Cadastra uma nova transação com todas as validações e regras de negócio
    /// Regra: Pessoas menores de 18 anos só podem registrar despesas
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] Transacao transacao)
    {
        // Validação básica dos dados recebidos
        if (!ModelState.IsValid)
        {
            var erros = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage);

            return BadRequest(new { Mensagem = "Dados inválidos", Erros = erros });
        }

        // Validação: descrição obrigatória
        if (string.IsNullOrWhiteSpace(transacao.Descricao))
            return BadRequest(new { Mensagem = "A descrição é obrigatória." });
        transacao.Descricao = transacao.Descricao.Trim();

        // Validação: valor deve ser maior que zero
        if (transacao.Valor <= 0)
            return BadRequest(new { Mensagem = "O valor da transação deve ser maior que zero." });

        // Validação: tipo deve ser 0 (Receita) ou 1 (Despesa)
        if (transacao.Tipo != 0 && transacao.Tipo != 1)
            return BadRequest(new { Mensagem = "Tipo inválido. Use 0 para Receita ou 1 para Despesa." });

        // Validação: pessoa informada existe no cadastro (do usuário logado)
        var pessoa = await _pessoaService.ObterPorIdAsync(User.ObterUsuarioId(), transacao.PessoaId);
        if (pessoa == null)
            return BadRequest(new { Mensagem = "Pessoa não encontrada. Informe um ID de pessoa válido." });

        // REGRA DE NEGÓCIO OBRIGATÓRIA PARA O DESAFIO
        if (pessoa.Idade < 18 && transacao.Tipo == 0)
        {
            return BadRequest(new
            {
                Mensagem = "Regra de negócio: Pessoas menores de 18 anos não podem cadastrar receitas, apenas despesas."
            });
        }

        // Se passou por todas as validações, salva a transação
        var novaTransacao = await _service.CriarAsync(transacao);
        return CreatedAtAction(nameof(ObterPorId), new { id = novaTransacao.Id }, new
        {
            id = novaTransacao.Id,
            descricao = novaTransacao.Descricao,
            valor = novaTransacao.Valor,
            tipo = novaTransacao.Tipo,
            pessoaId = novaTransacao.PessoaId,
            nomePessoa = pessoa.Nome
        });
    }

    /// <summary>
    /// Busca uma transação pelo seu ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> ObterPorId(int id)
    {
        var transacao = await _service.ObterPorIdAsync(User.ObterUsuarioId(), id);
        if (transacao == null)
            return NotFound(new { Mensagem = "Transação não encontrada." });

        return Ok(new
        {
            id = transacao.Id,
            descricao = transacao.Descricao,
            valor = transacao.Valor,
            tipo = transacao.Tipo,
            pessoaId = transacao.PessoaId,
            nomePessoa = transacao.Pessoa?.Nome ?? string.Empty
        });
    }

    /// <summary>
    /// Exclui uma transação pelo seu ID
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var excluido = await _service.ExcluirAsync(User.ObterUsuarioId(), id);
        return excluido ? NoContent() : NotFound(new { Mensagem = "Transação não encontrada." });
    }
}