import { useEffect, useRef, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { carregarGoogle, GOOGLE_CLIENT_ID, loginMicrosoft, MICROSOFT_CLIENT_ID } from '../auth/social';
import { AuthResponse } from '../auth/tipos';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  onErro: (mensagem: string | null) => void;
}

/**
 * Botões "Entrar com Google" e "Entrar com Microsoft (Hotmail/Outlook)".
 * Servem tanto para login quanto para cadastro: se a conta ainda não existe,
 * a API pede para completar CPF, RG, telefone e data de nascimento.
 */
export default function BotoesSociais({ estilos, modoEscuro, onErro }: Props) {
  const { processarResposta } = useAuth();
  const divGoogle = useRef<HTMLDivElement>(null);
  const [processando, setProcessando] = useState(false);

  const enviarToken = async (provedor: 'google' | 'microsoft', idToken: string) => {
    setProcessando(true);
    onErro(null);
    try {
      const r = await api.post<AuthResponse>('/Auth/social', { provedor, idToken });
      processarResposta(r.data);
    } catch (err) {
      onErro(mensagemDeErro(err, 'Não foi possível entrar com a conta social.'));
    } finally {
      setProcessando(false);
    }
  };

  // Renderiza o botão oficial do Google
  useEffect(() => {
    if (!GOOGLE_CLIENT_ID) return;
    let ativo = true;
    carregarGoogle()
      .then(() => {
        if (!ativo || !divGoogle.current) return;
        window.google.accounts.id.initialize({
          client_id: GOOGLE_CLIENT_ID,
          callback: (resp: { credential: string }) => enviarToken('google', resp.credential),
        });
        window.google.accounts.id.renderButton(divGoogle.current, {
          theme: modoEscuro ? 'filled_black' : 'outline',
          size: 'large',
          text: 'continue_with',
          locale: 'pt-BR',
          width: 280,
        });
      })
      .catch((e: Error) => onErro(e.message));
    return () => {
      ativo = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [modoEscuro]);

  const entrarMicrosoft = async () => {
    try {
      const idToken = await loginMicrosoft();
      await enviarToken('microsoft', idToken);
    } catch (err: any) {
      // Usuário fechou o popup: não é um erro a exibir
      if (err?.errorCode === 'user_cancelled') return;
      onErro(err?.response ? mensagemDeErro(err, 'Erro no login Microsoft.') : 'Não foi possível entrar com a conta Microsoft.');
    }
  };

  const semConfiguracao = !GOOGLE_CLIENT_ID && !MICROSOFT_CLIENT_ID;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: '10px' }}>
      {GOOGLE_CLIENT_ID && <div ref={divGoogle} style={{ minHeight: 44 }} />}
      {MICROSOFT_CLIENT_ID && (
        <button
          type="button"
          onClick={entrarMicrosoft}
          disabled={processando}
          style={{
            ...estilos.botao,
            width: 280,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            gap: '10px',
            backgroundColor: modoEscuro ? '#2f2f2f' : '#ffffff',
            color: modoEscuro ? '#ffffff' : '#5e5e5e',
            border: `1px solid ${modoEscuro ? '#5e5e5e' : '#8c8c8c'}`,
          }}
        >
          <svg width="18" height="18" viewBox="0 0 21 21" aria-hidden="true">
            <rect x="1" y="1" width="9" height="9" fill="#f25022" />
            <rect x="11" y="1" width="9" height="9" fill="#7fba00" />
            <rect x="1" y="11" width="9" height="9" fill="#00a4ef" />
            <rect x="11" y="11" width="9" height="9" fill="#ffb900" />
          </svg>
          Continuar com Microsoft (Hotmail/Outlook)
        </button>
      )}
      {semConfiguracao && (
        <p style={{ ...estilos.textoSuave, textAlign: 'center', margin: 0 }}>
          Login com Google e Microsoft disponível após configurar os Client IDs (veja o README).
        </p>
      )}
      {processando && <p style={{ ...estilos.textoSuave, margin: 0 }}>Entrando...</p>}
    </div>
  );
}
