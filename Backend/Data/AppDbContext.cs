using Backend.Models;
using Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Backend.Data;

public class AppDbContext : DbContext
{
    private readonly ProtecaoDados _protecao;

    public AppDbContext(DbContextOptions<AppDbContext> options, ProtecaoDados protecao) : base(options)
    {
        _protecao = protecao;
    }

    public DbSet<Pessoa> Pessoas { get; set; }
    public DbSet<Transacao> Transacoes { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<RegistroAuditoria> Auditoria { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Campos pessoais criptografados de forma transparente ao gravar/ler
        var cifrado = new ValueConverter<string, string>(v => _protecao.Cifrar(v), v => _protecao.Decifrar(v));
        var cifradoOpcional = new ValueConverter<string?, string?>(
            v => v == null ? null : _protecao.Cifrar(v),
            v => v == null ? null : _protecao.Decifrar(v));

        modelBuilder.Entity<Usuario>(u =>
        {
            u.Property(x => x.Cpf).HasConversion(cifrado);
            u.Property(x => x.Rg).HasConversion(cifrado);
            u.Property(x => x.Telefone).HasConversion(cifrado);
            u.Property(x => x.DoisFatoresSegredo).HasConversion(cifradoOpcional);
            u.Property(x => x.DoisFatoresSegredoPendente).HasConversion(cifradoOpcional);

            u.HasIndex(x => x.Email).IsUnique();
            u.HasIndex(x => x.CpfHash).IsUnique();
            u.HasIndex(x => x.GoogleId).IsUnique();
            u.HasIndex(x => x.MicrosoftId).IsUnique();
            u.Property(x => x.Perfil).HasDefaultValue(Perfis.Usuario);
        });

        modelBuilder.Entity<RegistroAuditoria>().HasIndex(r => r.DataHora);

        // Excluir um usuário remove as pessoas dele (e, em cascata, as transações)
        modelBuilder.Entity<Pessoa>()
            .HasOne(p => p.Usuario)
            .WithMany(u => u.Pessoas)
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // Regra do desafio: excluir uma pessoa apaga todas as suas transações
        modelBuilder.Entity<Transacao>()
            .HasOne(t => t.Pessoa)
            .WithMany(p => p.Transacoes)
            .HasForeignKey(t => t.PessoaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
