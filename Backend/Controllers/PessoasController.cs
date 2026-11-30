using Backend.Models;
using Backend.Services;
using Backend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PessoasController : ControllerBase
{
    private readonly IPessoaService _service;

    public PessoasController(IPessoaService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<Pessoa>> Criar([FromBody] Pessoa pessoa)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (string.IsNullOrWhiteSpace(pessoa.Nome) || pessoa.Nome.Trim().Length < 2)
            return BadRequest(new { Mensagem = "O nome deve ter entre 2 e 80 caracteres" });

        var novaPessoa = await _service.CriarAsync(User.ObterUsuarioId(), pessoa);
        return CreatedAtAction(nameof(ObterPorId), new { id = novaPessoa.Id }, novaPessoa);
    }

    [HttpGet]
    public async Task<ActionResult<List<Pessoa>>> ListarTodas()
    {
        var pessoas = await _service.ListarTodasAsync(User.ObterUsuarioId());
        return Ok(pessoas);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Pessoa>> ObterPorId(int id)
    {
        var pessoa = await _service.ObterPorIdAsync(User.ObterUsuarioId(), id);
        if (pessoa == null)
            return NotFound(new { Mensagem = "Pessoa não encontrada." });

        return Ok(pessoa);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var excluido = await _service.ExcluirAsync(User.ObterUsuarioId(), id);
        if (!excluido)
            return NotFound(new { Mensagem = "Pessoa não encontrada." });

        return NoContent();
    }
}
