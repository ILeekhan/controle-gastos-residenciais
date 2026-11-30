import { createContext, ReactNode, useCallback, useContext, useEffect, useState } from 'react';
import api, { API_ORIGEM, CHAVE_TOKEN } from '../api';
import { AuthResponse, CadastroSocialPendente, Usuario } from './tipos';

interface AuthContextValor {
  usuario: Usuario | null;
  carregandoSessao: boolean;
  /** Token temporário aguardando o código do autenticador (2FA). */
  doisFatoresPendente: string | null;
  /** Conta Google/Microsoft nova aguardando CPF, RG, telefone e nascimento. */
  cadastroSocialPendente: CadastroSocialPendente | null;
  processarResposta: (resposta: AuthResponse) => void;
  atualizarUsuario: (usuario: Usuario) => void;
  cancelarPendencias: () => void;
  sair: () => void;
}

const AuthContext = createContext<AuthContextValor | null>(null);

/** Decodifica o 'exp' do JWT para não reutilizar um token já expirado. */
function tokenExpirado(token: string): boolean {
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    return !payload.exp || payload.exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}

export function urlFoto(usuario: Usuario | null): string | null {
  return usuario?.fotoUrl ? `${API_ORIGEM}${usuario.fotoUrl}` : null;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<Usuario | null>(null);
  const [carregandoSessao, setCarregandoSessao] = useState(true);
  const [doisFatoresPendente, setDoisFatoresPendente] = useState<string | null>(null);
  const [cadastroSocialPendente, setCadastroSocialPendente] = useState<CadastroSocialPendente | null>(null);

  const sair = useCallback(() => {
    localStorage.removeItem(CHAVE_TOKEN);
    setUsuario(null);
    setDoisFatoresPendente(null);
    setCadastroSocialPendente(null);
  }, []);

  // Restaura a sessão salva ao abrir a página
  useEffect(() => {
    const token = localStorage.getItem(CHAVE_TOKEN);
    if (!token || tokenExpirado(token)) {
      localStorage.removeItem(CHAVE_TOKEN);
      setCarregandoSessao(false);
      return;
    }
    api.get<Usuario>('/Usuarios/me')
      .then((r) => setUsuario(r.data))
      .catch(() => localStorage.removeItem(CHAVE_TOKEN))
      .finally(() => setCarregandoSessao(false));
  }, []);

  useEffect(() => {
    window.addEventListener('sessao-expirada', sair);
    return () => window.removeEventListener('sessao-expirada', sair);
  }, [sair]);

  const processarResposta = useCallback((r: AuthResponse) => {
    if (r.token && r.usuario) {
      localStorage.setItem(CHAVE_TOKEN, r.token);
      setUsuario(r.usuario);
      setDoisFatoresPendente(null);
      setCadastroSocialPendente(null);
    } else if (r.requerDoisFatores && r.tokenTemporario) {
      setDoisFatoresPendente(r.tokenTemporario);
      setCadastroSocialPendente(null);
    } else if (r.requerCadastro && r.tokenCadastro) {
      setCadastroSocialPendente({
        tokenCadastro: r.tokenCadastro,
        nomeSugerido: r.nomeSugerido ?? '',
        email: r.emailSocial ?? '',
      });
      setDoisFatoresPendente(null);
    }
  }, []);

  const cancelarPendencias = useCallback(() => {
    setDoisFatoresPendente(null);
    setCadastroSocialPendente(null);
  }, []);

  return (
    <AuthContext.Provider value={{
      usuario, carregandoSessao, doisFatoresPendente, cadastroSocialPendente,
      processarResposta, atualizarUsuario: setUsuario, cancelarPendencias, sair,
    }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValor {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth deve ser usado dentro de <AuthProvider>.');
  return ctx;
}
