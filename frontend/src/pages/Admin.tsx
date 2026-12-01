import { FormEvent, useCallback, useEffect, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';

interface Props {
  estilos: Estilos;
  irParaPerfil: () => void;
}

interface Resumo {
  usuarios: number;
  administradores: number;
  bloqueados: number;
  comDoisFatores: number;
  pessoas: number;
  transacoes: number;
}

interface UsuarioAdmin {
  id: number;
  nomeCompleto: string;
  email: string;
  cpf: string;
  administrador: boolean;
  bloqueado: boolean;
  doisFatoresAtivo: boolean;
  criadoEm: string;
  google: boolean;
  microsoft: boolean;
  pessoas: number;
}

interface Pagina {
  total: number;
  pagina: number;
  porPagina: number;
  usuarios: UsuarioAdmin[];
}

interface RegistroAuditoria {
  id: number;
  dataHora: string;
  adminEmail: string;
  acao: string;
  usuarioAlvoEmail: string | null;
  ip: string | null;
}

const NOMES_ACOES: Record<string, string> = {
  bloquear: '🔒 Bloqueou',
  desbloquear: '🔓 Desbloqueou',
  promover: '⭐ Promoveu a administrador',
  rebaixar: '⬇️ Removeu administrador de',
  'resetar-2fa': '🔑 Resetou o 2FA de',
  excluir: '🗑️ Excluiu a conta de',
};

const formatarDataHora = (iso: string) =>
  new Date(iso.endsWith('Z') ? iso : `${iso}Z`).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' });

/** Painel do administrador geral: gestão de contas e auditoria. Não exibe finanças de outros usuários. */
export default function Admin({ estilos, irParaPerfil }: Props) {
  const { usuario } = useAuth();
  const [resumo, setResumo] = useState<Resumo | null>(null);
  const [pagina, setPagina] = useState<Pagina | null>(null);
  const [auditoria, setAuditoria] = useState<RegistroAuditoria[]>([]);
  const [busca, setBusca] = useState('');
  const [numeroPagina, setNumeroPagina] = useState(1);
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  const carregar = useCallback(async (termo: string, pag: number) => {
    setCarregando(true);
    setErro(null);
    try {
      const [r, u, a] = await Promise.all([
        api.get<Resumo>('/Admin/resumo'),
        api.get<Pagina>('/Admin/usuarios', { params: { busca: termo || undefined, pagina: pag } }),
        api.get<RegistroAuditoria[]>('/Admin/auditoria'),
      ]);
      setResumo(r.data);
      setPagina(u.data);
      setAuditoria(a.data);
    } catch (err) {
      setErro(mensagemDeErro(err, 'Erro ao carregar o painel.'));
    } finally {
      setCarregando(false);
    }
  }, []);

  useEffect(() => {
    if (usuario?.doisFatoresAtivo) carregar('', 1);
  }, [carregar, usuario?.doisFatoresAtivo]);

  // O painel exige 2FA (a API também bloqueia)
  if (!usuario?.doisFatoresAtivo) {
    return (
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>🛡️ Administração</h3>
        <p style={{ marginTop: 0 }}>
          Por segurança, o painel de administração só pode ser usado com a <strong>verificação em duas etapas</strong> ativa.
        </p>
        <button style={{ ...estilos.botao, ...estilos.botaoPrimario }} onClick={irParaPerfil}>
          Ativar no meu perfil
        </button>
      </div>
    );
  }

  const buscar = (e: FormEvent) => {
    e.preventDefault();
    setNumeroPagina(1);
    carregar(busca, 1);
  };

  const mudarPagina = (nova: number) => {
    setNumeroPagina(nova);
    carregar(busca, nova);
  };

  const executar = async (u: UsuarioAdmin, acao: string, confirmacao: string) => {
    if (!window.confirm(confirmacao)) return;
    try {
      if (acao === 'excluir') await api.delete(`/Admin/usuarios/${u.id}`);
      else await api.post(`/Admin/usuarios/${u.id}/${acao}`);
      await carregar(busca, numeroPagina);
    } catch (err) {
      alert(mensagemDeErro(err, 'Não foi possível executar a ação.'));
    }
  };

  const botaoPequeno = { ...estilos.botao, padding: '5px 9px', fontSize: '0.8rem' };
  const totalPaginas = pagina ? Math.max(1, Math.ceil(pagina.total / pagina.porPagina)) : 1;

  const cartoesResumo = resumo ? [
    ['👥', 'Usuários', resumo.usuarios],
    ['🛡️', 'Administradores', resumo.administradores],
    ['🔐', 'Com 2FA', resumo.comDoisFatores],
    ['🔒', 'Bloqueados', resumo.bloqueados],
    ['👨‍👩‍👧', 'Pessoas', resumo.pessoas],
    ['💸', 'Transações', resumo.transacoes],
  ] as const : [];

  return (
    <>
      <div style={{ ...estilos.cartao, ...estilos.cartaoDestaque }}>
        <h3 style={estilos.subtitulo}>🛡️ Administração geral</h3>
        <p style={{ ...estilos.textoSuave, marginTop: 0 }}>
          Gestão de contas. Por privacidade, as pessoas e transações de cada usuário não são exibidas aqui e
          CPFs aparecem mascarados. Todas as ações ficam registradas na auditoria.
        </p>
        {erro && <div role="alert" style={estilos.alertaErro}>{erro}</div>}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(140px, 1fr))', gap: '12px' }}>
          {cartoesResumo.map(([icone, rotulo, valor]) => (
            <div key={rotulo} style={{ ...estilos.cartao, borderTop: undefined, marginBottom: 0, padding: '12px 14px' }}>
              <div style={estilos.textoSuave}>{icone} {rotulo}</div>
              <div style={{ fontSize: '1.6rem', fontWeight: 700 }}>{valor}</div>
            </div>
          ))}
        </div>
      </div>

      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Contas</h3>
        <form onSubmit={buscar} style={{ ...estilos.formulario, marginBottom: '14px' }}>
          <input style={estilos.input} value={busca} onChange={(e) => setBusca(e.target.value)}
            placeholder="Buscar por nome, e-mail ou CPF completo" aria-label="Buscar usuários" />
          <button type="submit" disabled={carregando} style={{ ...estilos.botao, ...estilos.botaoPrimario }}>Buscar</button>
        </form>

        <div style={estilos.tabelaContainer}>
          <table style={{ ...estilos.tabela, minWidth: '760px' }}>
            <thead>
              <tr style={estilos.cabecalhoTabela}>
                <th style={estilos.celula}>Usuário</th>
                <th style={estilos.celula}>CPF</th>
                <th style={estilos.celula}>Situação</th>
                <th style={estilos.celula}>Cadastro</th>
                <th style={estilos.celula}>Ações</th>
              </tr>
            </thead>
            <tbody>
              {pagina?.usuarios.map((u) => {
                const souEu = u.id === usuario.id;
                return (
                  <tr key={u.id}>
                    <td style={estilos.celula}>
                      <strong>{u.nomeCompleto}</strong>{souEu && ' (você)'}
                      <div style={estilos.textoSuave}>{u.email}</div>
                      <div style={{ ...estilos.textoSuave, fontSize: '0.8rem' }}>
                        {[u.google && 'Google', u.microsoft && 'Microsoft'].filter(Boolean).join(' · ') || 'E-mail e senha'}
                        {' · '}{u.pessoas} pessoa(s)
                      </div>
                    </td>
                    <td style={{ ...estilos.celula, whiteSpace: 'nowrap' }}>{u.cpf}</td>
                    <td style={estilos.celula}>
                      {u.administrador && <div>⭐ Administrador</div>}
                      <div style={u.bloqueado ? estilos.despesa : undefined}>{u.bloqueado ? '🔒 Bloqueado' : '✅ Ativo'}</div>
                      <div style={estilos.textoSuave}>{u.doisFatoresAtivo ? '🔐 2FA ativo' : 'Sem 2FA'}</div>
                    </td>
                    <td style={estilos.celula}>{formatarDataHora(u.criadoEm)}</td>
                    <td style={estilos.celula}>
                      {souEu ? <span style={estilos.textoSuave}>—</span> : (
                        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '6px' }}>
                          {u.bloqueado
                            ? <button style={{ ...botaoPequeno, ...estilos.botaoSucesso }}
                                onClick={() => executar(u, 'desbloquear', `Desbloquear ${u.email}?`)}>Desbloquear</button>
                            : <button style={{ ...botaoPequeno, ...estilos.botaoSecundario }}
                                onClick={() => executar(u, 'bloquear', `Bloquear ${u.email}? A pessoa será desconectada na hora.`)}>Bloquear</button>}
                          {u.administrador
                            ? <button style={{ ...botaoPequeno, ...estilos.botaoSecundario }}
                                onClick={() => executar(u, 'rebaixar', `Remover o acesso de administrador de ${u.email}?`)}>Remover admin</button>
                            : <button style={{ ...botaoPequeno, ...estilos.botaoSecundario }}
                                onClick={() => executar(u, 'promover', `Tornar ${u.email} ADMINISTRADOR? Ele poderá gerenciar todas as contas.`)}>Tornar admin</button>}
                          {u.doisFatoresAtivo && (
                            <button style={{ ...botaoPequeno, ...estilos.botaoSecundario }}
                              onClick={() => executar(u, 'resetar-2fa',
                                `Resetar o 2FA de ${u.email}? Faça isso só depois de confirmar a identidade da pessoa (ex.: por telefone).`)}>
                              Resetar 2FA
                            </button>
                          )}
                          <button style={{ ...botaoPequeno, ...estilos.botaoPerigo }}
                            onClick={() => executar(u, 'excluir',
                              `EXCLUIR DEFINITIVAMENTE a conta de ${u.email} e todos os dados dela? Não há como desfazer.`)}>
                            Excluir
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                );
              })}
              {pagina?.usuarios.length === 0 && (
                <tr><td style={estilos.celula} colSpan={5}>Nenhuma conta encontrada.</td></tr>
              )}
            </tbody>
          </table>
        </div>

        {pagina && totalPaginas > 1 && (
          <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', gap: '10px', marginTop: '12px' }}>
            <button style={{ ...estilos.botao, ...estilos.botaoSecundario }} disabled={numeroPagina <= 1}
              onClick={() => mudarPagina(numeroPagina - 1)}>← Anterior</button>
            <span style={estilos.textoSuave}>Página {numeroPagina} de {totalPaginas}</span>
            <button style={{ ...estilos.botao, ...estilos.botaoSecundario }} disabled={numeroPagina >= totalPaginas}
              onClick={() => mudarPagina(numeroPagina + 1)}>Próxima →</button>
          </div>
        )}
      </div>

      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Auditoria (últimas 100 ações)</h3>
        {auditoria.length === 0 ? (
          <p style={{ margin: 0 }}>Nenhuma ação administrativa registrada.</p>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0, margin: 0 }}>
            {auditoria.map((r) => (
              <li key={r.id} style={estilos.itemLista}>
                <span>
                  <strong>{r.adminEmail}</strong> {NOMES_ACOES[r.acao] ?? r.acao} <strong>{r.usuarioAlvoEmail}</strong>
                </span>
                <span style={estilos.textoSuave}>{formatarDataHora(r.dataHora)}{r.ip ? ` · IP ${r.ip}` : ''}</span>
              </li>
            ))}
          </ul>
        )}
      </div>
    </>
  );
}
