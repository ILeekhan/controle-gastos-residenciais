import { FormEvent, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { AuthResponse } from '../auth/tipos';
import BotoesSociais from '../components/BotoesSociais';
import LayoutAutenticacao from '../components/LayoutAutenticacao';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
  irParaCadastro: () => void;
}

export default function Login({ estilos, modoEscuro, setModoEscuro, irParaCadastro }: Props) {
  const { processarResposta } = useAuth();
  const [email, setEmail] = useState('');
  const [senha, setSenha] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  const entrar = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    setCarregando(true);
    try {
      const r = await api.post<AuthResponse>('/Auth/login', { email: email.trim(), senha });
      processarResposta(r.data);
    } catch (err) {
      setErro(mensagemDeErro(err, 'Não foi possível entrar.'));
    } finally {
      setCarregando(false);
    }
  };

  return (
    <LayoutAutenticacao estilos={estilos} modoEscuro={modoEscuro} setModoEscuro={setModoEscuro}
      titulo="Bem-vindo(a) de volta" subtitulo="Entre para acessar seu controle de gastos">
      <form onSubmit={entrar} style={estilos.formularioVertical}>
        {erro && <div role="alert" style={estilos.alertaErro}>{erro}</div>}
        <label style={estilos.rotulo}>
          E-mail
          <input style={estilos.campo} type="email" value={email} autoComplete="email" required
            disabled={carregando} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label style={estilos.rotulo}>
          Senha
          <input style={estilos.campo} type="password" value={senha} autoComplete="current-password" required
            disabled={carregando} onChange={(e) => setSenha(e.target.value)} />
        </label>
        <button type="submit" disabled={carregando} style={{ ...estilos.botao, ...estilos.botaoPrimario }}>
          {carregando ? 'Entrando...' : 'Entrar'}
        </button>
      </form>
      <p style={{ ...estilos.textoSuave, textAlign: 'center', fontSize: '0.82rem', marginBottom: 0 }}>
        Criou a conta com Google ou Microsoft? Use o botão correspondente.
      </p>

      <div style={estilos.divisor}><hr style={{ flex: 1 }} />ou<hr style={{ flex: 1 }} /></div>
      <BotoesSociais estilos={estilos} modoEscuro={modoEscuro} onErro={setErro} />

      <p style={{ textAlign: 'center', marginBottom: 0 }}>
        Ainda não tem conta?{' '}
        <button type="button" style={estilos.link} onClick={irParaCadastro}>Cadastre-se</button>
      </p>
    </LayoutAutenticacao>
  );
}
