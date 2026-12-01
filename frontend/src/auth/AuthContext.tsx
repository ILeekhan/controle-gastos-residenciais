import { createContext, ReactNode, useCallback, useContext, useEffect, useState } from 'react';
import api, { API_ORIGEM } from '../api';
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
  sair: () => Promise<void>;
  /** Encerra a sessão em todos os dispositivos (invalida tokens copiados/roubados). */
  sairDeTodos: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValor | null>(null);

export function urlFoto(usuario: Usuario | null): string | null {
  return usuario?.fotoUrl ? `${API_ORIGEM}${usuario.fotoUrl}` : null;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<Usuario | null>(null);
  const [carregandoSessao, setCarregandoSessao] = useState(true);
  const [doisFatoresPendente, setDoisFatoresPendente] = useState<string | null>(null);
  const [cadastroSocialPendente, setCadastroSocialPendente] = useState<CadastroSocialPendente | null>(null);

  const limparSessaoLocal = useCallback(() => {
    setUsuario(null);
    setDoisFatoresPendente(null);
    setCadastroSocialPendente(null);
  }, []);

  const sair = useCallback(async () => {
    try {
      await api.post('/Auth/sair'); // apaga o cookie httpOnly (o JavaScript não consegue apagá-lo)
    } catch {
      /* mesmo offline, a tela volta ao login */
    }
    limparSessaoLocal();
  }, [limparSessaoLocal]);

  const sairDeTodos = useCallback(async () => {
    await api.post('/Auth/sair-todos');
    limparSessaoLocal();
  }, [limparSessaoLocal]);

  // Restaura a sessão (cookie) ao abrir a página
  useEffect(() => {
    api.get<{ usuario: Usuario | null }>('/Auth/sessao')
      .then((r) => setUsuario(r.data.usuario))
      .catch(() => setUsuario(null))
      .finally(() => setCarregandoSessao(false));
  }, []);

  useEffect(() => {
    window.addEventListener('sessao-expirada', limparSessaoLocal);
    return () => window.removeEventListener('sessao-expirada', limparSessaoLocal);
  }, [limparSessaoLocal]);

  const processarResposta = useCallback((r: AuthResponse) => {
    if (r.usuario) {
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
      processarResposta, atualizarUsuario: setUsuario, cancelarPendencias, sair, sairDeTodos,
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
