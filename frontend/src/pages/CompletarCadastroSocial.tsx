import { FormEvent, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { AuthResponse } from '../auth/tipos';
import CamposDadosPessoais, { DADOS_PESSOAIS_VAZIOS, DadosPessoais } from '../components/CamposDadosPessoais';
import LayoutAutenticacao from '../components/LayoutAutenticacao';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';
import { somenteDigitos, validarDadosPessoais } from '../utils/validacoes';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
}

/** Primeiro acesso com Google/Microsoft: coleta os dados obrigatórios e confirma a maioridade. */
export default function CompletarCadastroSocial({ estilos, modoEscuro, setModoEscuro }: Props) {
  const { cadastroSocialPendente, processarResposta, cancelarPendencias } = useAuth();
  const [dados, setDados] = useState<DadosPessoais>({
    ...DADOS_PESSOAIS_VAZIOS,
    nomeCompleto: cadastroSocialPendente?.nomeSugerido ?? '',
  });
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  const concluir = async (e: FormEvent) => {
    e.preventDefault();
    const problema = validarDadosPessoais(dados);
    if (problema) {
      setErro(problema);
      return;
    }
    setErro(null);
    setCarregando(true);
    try {
      const r = await api.post<AuthResponse>('/Auth/social/completar', {
        tokenCadastro: cadastroSocialPendente?.tokenCadastro,
        nomeCompleto: dados.nomeCompleto.trim(),
        cpf: somenteDigitos(dados.cpf),
        rg: dados.rg,
        telefone: somenteDigitos(dados.telefone),
        dataNascimento: dados.dataNascimento,
      });
      processarResposta(r.data);
    } catch (err) {
      setErro(mensagemDeErro(err, 'Não foi possível concluir o cadastro.'));
    } finally {
      setCarregando(false);
    }
  };

  return (
    <LayoutAutenticacao estilos={estilos} modoEscuro={modoEscuro} setModoEscuro={setModoEscuro}
      titulo="Complete seu cadastro">
      <p style={{ marginTop: 0 }}>
        Conta: <strong>{cadastroSocialPendente?.email}</strong>
      </p>
      <form onSubmit={concluir} style={estilos.formularioVertical} noValidate>
        {erro && <div role="alert" style={estilos.alertaErro}>{erro}</div>}
        <CamposDadosPessoais estilos={estilos} dados={dados} onChange={setDados} desabilitado={carregando} />
        <button type="submit" disabled={carregando} style={{ ...estilos.botao, ...estilos.botaoSucesso }}>
          {carregando ? 'Salvando...' : 'Concluir cadastro'}
        </button>
        <button type="button" onClick={cancelarPendencias} style={{ ...estilos.botao, ...estilos.botaoSecundario }}>
          Cancelar
        </button>
      </form>
    </LayoutAutenticacao>
  );
}
