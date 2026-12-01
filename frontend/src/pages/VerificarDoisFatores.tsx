import { FormEvent, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { AuthResponse } from '../auth/tipos';
import LayoutAutenticacao from '../components/LayoutAutenticacao';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
}

/** Segunda etapa do login: código de 6 dígitos do aplicativo autenticador (ou código de recuperação). */
export default function VerificarDoisFatores({ estilos, modoEscuro, setModoEscuro }: Props) {
  const { doisFatoresPendente, processarResposta, cancelarPendencias } = useAuth();
  const [codigo, setCodigo] = useState('');
  const [usarRecuperacao, setUsarRecuperacao] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  const verificar = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    setCarregando(true);
    try {
      const r = await api.post<AuthResponse>('/Auth/2fa/verificar', {
        tokenTemporario: doisFatoresPendente,
        codigo: codigo.trim(),
      });
      processarResposta(r.data);
    } catch (err) {
      setErro(mensagemDeErro(err, 'Código inválido.'));
      setCodigo('');
    } finally {
      setCarregando(false);
    }
  };

  return (
    <LayoutAutenticacao estilos={estilos} modoEscuro={modoEscuro} setModoEscuro={setModoEscuro}
      titulo="Verificação em duas etapas">
      <form onSubmit={verificar} style={estilos.formularioVertical}>
        <p style={{ margin: 0 }}>
          {usarRecuperacao
            ? 'Digite um dos códigos de recuperação que você salvou ao ativar a verificação.'
            : 'Abra o aplicativo autenticador (Google Authenticator, Microsoft Authenticator, Authy...) e digite o código de 6 dígitos.'}
        </p>
        {erro && <div role="alert" style={estilos.alertaErro}>{erro}</div>}
        <input
          style={{ ...estilos.campo, fontSize: '1.4rem', letterSpacing: usarRecuperacao ? '2px' : '8px', textAlign: 'center' }}
          value={codigo}
          onChange={(e) => setCodigo(usarRecuperacao
            ? e.target.value.toUpperCase().slice(0, 11)
            : e.target.value.replace(/\D/g, '').slice(0, 6))}
          inputMode={usarRecuperacao ? 'text' : 'numeric'}
          autoComplete="one-time-code"
          placeholder={usarRecuperacao ? 'XXXXX-XXXXX' : '000000'}
          aria-label="Código de verificação"
          autoFocus
          required
          disabled={carregando}
        />
        <button type="submit" disabled={carregando} style={{ ...estilos.botao, ...estilos.botaoPrimario }}>
          {carregando ? 'Verificando...' : 'Verificar'}
        </button>
        <button type="button" style={{ ...estilos.link, alignSelf: 'center' }}
          onClick={() => { setUsarRecuperacao(!usarRecuperacao); setCodigo(''); setErro(null); }}>
          {usarRecuperacao ? 'Usar o código do aplicativo' : 'Perdeu o celular? Usar código de recuperação'}
        </button>
        <button type="button" onClick={cancelarPendencias} style={{ ...estilos.botao, ...estilos.botaoSecundario }}>
          Voltar ao login
        </button>
      </form>
    </LayoutAutenticacao>
  );
}
