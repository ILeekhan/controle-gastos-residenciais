import { useCallback, useEffect, useState } from 'react';
import api from '../api';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';
import { formatarMoeda } from '../utils/validacoes';

interface Pessoa {
  id: number;
  nome: string;
  idade: number;
}

interface Transacao {
  id: number;
  descricao: string;
  valor: number;
  tipo: number;
  pessoaId: number;
  nomePessoa: string;
}

interface Totais {
  porPessoa: {
    pessoaId: number;
    nome: string;
    idade: number;
    totalReceitas: number;
    totalDespesas: number;
    saldo: number;
  }[];
  geral: {
    totalReceitas: number;
    totalDespesas: number;
    saldoLiquido: number;
  };
}

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
}

/** Tela principal do desafio: cadastro de pessoas e transações e consulta de totais. */
export default function Painel({ estilos, modoEscuro }: Props) {
  const [pessoas, setPessoas] = useState<Pessoa[]>([]);
  const [transacoes, setTransacoes] = useState<Transacao[]>([]);
  const [totais, setTotais] = useState<Totais | null>(null);
  const [carregando, setCarregando] = useState(false);

  const [novaPessoa, setNovaPessoa] = useState({ nome: '', idade: '' });
  const [novaTransacao, setNovaTransacao] = useState({
    descricao: '',
    valor: '',
    tipo: 1,
    pessoaId: '',
  });

  const carregarDados = useCallback(async () => {
    setCarregando(true);
    try {
      const [resPessoas, resTransacoes, resTotais] = await Promise.all([
        api.get<Pessoa[]>('/Pessoas'),
        api.get<Transacao[]>('/Transacoes'),
        api.get<Totais>('/Transacoes/totais'),
      ]);
      setPessoas(resPessoas.data);
      setTransacoes(resTransacoes.data);
      setTotais(resTotais.data);
    } catch (err: any) {
      console.error('Erro ao carregar dados:', err);
      // 401 já é tratado globalmente (volta para o login)
      if (err?.response?.status !== 401) alert(mensagemDeErro(err, 'Erro ao carregar os dados.'));
    } finally {
      setCarregando(false);
    }
  }, []);

  useEffect(() => {
    carregarDados();
  }, [carregarDados]);

  const cadastrarPessoa = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!novaPessoa.nome.trim() || !novaPessoa.idade) return;

    setCarregando(true);
    try {
      await api.post('/Pessoas', {
        nome: novaPessoa.nome.trim(),
        idade: Number(novaPessoa.idade),
      });
      setNovaPessoa({ nome: '', idade: '' });
      await carregarDados();
      alert('Pessoa cadastrada com sucesso!');
    } catch (err: any) {
      console.error('Erro ao cadastrar pessoa:', err.response?.data);
      alert(mensagemDeErro(err, 'Erro ao cadastrar pessoa.'));
    } finally {
      setCarregando(false);
    }
  };

  const cadastrarTransacao = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!novaTransacao.descricao.trim() || !novaTransacao.valor || !novaTransacao.pessoaId) return;

    // Aceita "1.234,56", "1234,56" e "1234.56"
    const texto = novaTransacao.valor.trim();
    const normalizado = texto.includes(',') ? texto.replace(/\./g, '').replace(',', '.') : texto;
    const valorNumerico = Number(normalizado);
    if (!Number.isFinite(valorNumerico) || valorNumerico <= 0) {
      alert('Informe um valor maior que zero.');
      return;
    }

    setCarregando(true);
    try {
      await api.post('/Transacoes', {
        descricao: novaTransacao.descricao.trim(),
        valor: Math.round(valorNumerico * 100) / 100,
        tipo: novaTransacao.tipo,
        pessoaId: Number(novaTransacao.pessoaId),
      });
      setNovaTransacao({ descricao: '', valor: '', tipo: 1, pessoaId: '' });
      await carregarDados();
      alert('Transação cadastrada com sucesso!');
    } catch (err: any) {
      console.error('Erro ao cadastrar transação:', err.response?.data);
      alert(mensagemDeErro(err, 'Erro ao cadastrar transação.'));
    } finally {
      setCarregando(false);
    }
  };

  const excluirPessoa = async (id: number) => {
    if (!window.confirm('Deseja excluir? Todas as transações dessa pessoa serão apagadas.')) return;

    setCarregando(true);
    try {
      await api.delete(`/Pessoas/${id}`);
      await carregarDados();
      alert('Pessoa excluída com sucesso!');
    } catch (err: any) {
      console.error('Erro ao excluir:', err.response?.data);
      alert(mensagemDeErro(err, 'Erro ao excluir pessoa.'));
    } finally {
      setCarregando(false);
    }
  };

  const pessoaSelecionada = pessoas.find((p) => p.id === Number(novaTransacao.pessoaId));
  const somenteDespesa = !!pessoaSelecionada && pessoaSelecionada.idade < 18;

  return (
    <>
      {carregando && (
        <div style={estilos.mensagemCarregando}>
          ⏳ Processando...
        </div>
      )}

      {/* Cadastro de Pessoa */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Cadastrar Pessoa</h3>
        <form onSubmit={cadastrarPessoa} style={estilos.formulario}>
          <input
            type="text"
            placeholder="Nome completo"
            aria-label="Nome da pessoa"
            value={novaPessoa.nome}
            onChange={(e) => setNovaPessoa({ ...novaPessoa, nome: e.target.value })}
            style={estilos.input}
            maxLength={80}
            required
            disabled={carregando}
          />
          <input
            type="number"
            placeholder="Idade"
            aria-label="Idade"
            min="1"
            max="120"
            value={novaPessoa.idade}
            onChange={(e) => setNovaPessoa({ ...novaPessoa, idade: e.target.value })}
            style={{ ...estilos.input, maxWidth: '120px' }}
            required
            disabled={carregando}
          />
          <button
            type="submit"
            disabled={carregando}
            style={{ ...estilos.botao, ...estilos.botaoSucesso }}
          >
            Cadastrar
          </button>
        </form>
      </div>

      {/* Cadastro de Transação */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Cadastrar Transação</h3>
        <form onSubmit={cadastrarTransacao} style={estilos.formulario}>
          <input
            type="text"
            placeholder="Descrição"
            aria-label="Descrição"
            value={novaTransacao.descricao}
            onChange={(e) => setNovaTransacao({ ...novaTransacao, descricao: e.target.value })}
            style={{ ...estilos.input, flex: '2 1 220px' }}
            maxLength={100}
            required
            disabled={carregando}
          />
          <input
            type="text"
            inputMode="decimal"
            placeholder="Valor (ex: 120,50)"
            aria-label="Valor"
            value={novaTransacao.valor}
            onChange={(e) => setNovaTransacao({ ...novaTransacao, valor: e.target.value })}
            style={{ ...estilos.input, maxWidth: '140px' }}
            required
            disabled={carregando}
          />
          <select
            value={somenteDespesa ? 1 : novaTransacao.tipo}
            onChange={(e) => setNovaTransacao({ ...novaTransacao, tipo: Number(e.target.value) })}
            style={{ ...estilos.input, maxWidth: '130px' }}
            aria-label="Tipo"
            disabled={carregando}
          >
            <option value={1}>Despesa</option>
            <option value={0} disabled={somenteDespesa}>Receita</option>
          </select>
          <select
            value={novaTransacao.pessoaId}
            onChange={(e) => {
              const pessoa = pessoas.find((p) => p.id === Number(e.target.value));
              // Regra de negócio: menores de 18 anos só podem ter despesas
              setNovaTransacao({
                ...novaTransacao,
                pessoaId: e.target.value,
                tipo: pessoa && pessoa.idade < 18 ? 1 : novaTransacao.tipo,
              });
            }}
            style={{ ...estilos.input, flex: '1 1 160px' }}
            aria-label="Pessoa"
            required
            disabled={carregando}
          >
            <option value="">Selecione a pessoa</option>
            {pessoas.map(p => (
              <option key={p.id} value={p.id}>{p.nome}</option>
            ))}
          </select>
          <button
            type="submit"
            disabled={carregando}
            style={{ ...estilos.botao, ...estilos.botaoPrimario }}
          >
            Adicionar
          </button>
        </form>
        {somenteDespesa && (
          <p style={{ ...estilos.textoSuave, marginBottom: 0 }}>
            Pessoas menores de 18 anos podem registrar apenas despesas.
          </p>
        )}
      </div>

      {/* Resumo Geral */}
      {totais && (
        <div style={{ ...estilos.cartao, backgroundColor: modoEscuro ? '#202b33' : '#eff6ff' }}>
          <h3 style={{ marginTop: 0, marginBottom: '14px', fontSize: '1.1rem' }}>Resumo Geral</h3>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '8px' }}>
            <p style={{ margin: 0 }}><strong>Total de Receitas:</strong> {formatarMoeda(totais.geral.totalReceitas)}</p>
            <p style={{ margin: 0 }}><strong>Total de Despesas:</strong> {formatarMoeda(totais.geral.totalDespesas)}</p>
            <p style={{ fontSize: '1.1rem', fontWeight: 'bold', margin: '6px 0 0' }}>
              Saldo Líquido: {formatarMoeda(totais.geral.saldoLiquido)}
            </p>
          </div>
        </div>
      )}

      {/* Totais por Pessoa */}
      {totais && totais.porPessoa.length > 0 && (
        <div style={estilos.cartao}>
          <h3 style={estilos.subtitulo}>Totais por Pessoa</h3>
          <div style={estilos.tabelaContainer}>
            <table style={estilos.tabela}>
              <thead>
                <tr style={estilos.cabecalhoTabela}>
                  <th style={estilos.celula}>Pessoa</th>
                  <th style={estilos.celula}>Receitas</th>
                  <th style={estilos.celula}>Despesas</th>
                  <th style={estilos.celula}>Saldo</th>
                </tr>
              </thead>
              <tbody>
                {totais.porPessoa.map(p => (
                  <tr key={p.pessoaId}>
                    <td style={estilos.celula}>{p.nome}</td>
                    <td style={{ ...estilos.celula, color: '#22c55e' }}>{formatarMoeda(p.totalReceitas)}</td>
                    <td style={{ ...estilos.celula, color: '#ef4444' }}>{formatarMoeda(p.totalDespesas)}</td>
                    <td style={{ ...estilos.celula, fontWeight: 600 }}>{formatarMoeda(p.saldo)}</td>
                  </tr>
                ))}
                <tr style={estilos.cabecalhoTabela}>
                  <td style={estilos.celula}>Total geral</td>
                  <td style={estilos.celula}>{formatarMoeda(totais.geral.totalReceitas)}</td>
                  <td style={estilos.celula}>{formatarMoeda(totais.geral.totalDespesas)}</td>
                  <td style={estilos.celula}>{formatarMoeda(totais.geral.saldoLiquido)}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Lista de Pessoas */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Pessoas Cadastradas</h3>
        {pessoas.length === 0 ? (
          <p style={{ margin: 0 }}>Nenhuma pessoa cadastrada ainda.</p>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0, margin: 0 }}>
            {pessoas.map(p => (
              <li key={p.id} style={estilos.itemLista}>
                <span>{p.nome} ({p.idade} anos)</span>
                <button
                  onClick={() => excluirPessoa(p.id)}
                  disabled={carregando}
                  style={{ ...estilos.botao, ...estilos.botaoPerigo, padding: '6px 10px', fontSize: '0.9rem' }}
                >
                  Excluir
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {/* Lista de Transações */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Transações</h3>
        {transacoes.length === 0 ? (
          <p style={{ margin: 0 }}>Nenhuma transação cadastrada ainda.</p>
        ) : (
          <div style={estilos.tabelaContainer}>
            <table style={estilos.tabela}>
              <thead>
                <tr style={estilos.cabecalhoTabela}>
                  <th style={estilos.celula}>Descrição</th>
                  <th style={estilos.celula}>Valor</th>
                  <th style={estilos.celula}>Tipo</th>
                  <th style={estilos.celula}>Pessoa</th>
                </tr>
              </thead>
              <tbody>
                {transacoes.map(t => (
                  <tr key={t.id}>
                    <td style={estilos.celula}>{t.descricao}</td>
                    <td style={estilos.celula}>{formatarMoeda(t.valor)}</td>
                    <td style={{ ...estilos.celula, color: t.tipo === 0 ? '#22c55e' : '#ef4444', fontWeight: 500 }}>
                      {t.tipo === 0 ? 'Receita' : 'Despesa'}
                    </td>
                    <td style={estilos.celula}>{t.nomePessoa}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </>
  );
}
