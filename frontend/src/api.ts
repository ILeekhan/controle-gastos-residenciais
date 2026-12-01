import axios from 'axios';

/** Endereço da API (pode ser trocado com REACT_APP_API_URL no arquivo .env.local). */
export const API_URL = process.env.REACT_APP_API_URL || 'http://localhost:5273/api';

/** Origem do backend (sem /api), usada para montar a URL das fotos de perfil. */
export const API_ORIGEM = API_URL.replace(/\/api\/?$/, '');

/**
 * A sessão fica em um cookie httpOnly definido pela API: o JavaScript da página nunca tem acesso ao token
 * (um eventual XSS não consegue roubá-lo). Por isso não há nada salvo em localStorage.
 */
const api = axios.create({
  baseURL: API_URL,
  timeout: 15000,
  withCredentials: true, // envia o cookie de sessão
  headers: {
    // Exigido pela API em requisições que alteram dados (proteção contra CSRF)
    'X-Requested-With': 'XMLHttpRequest',
  },
});

// Sessão expirada/revogada: avisa a aplicação para voltar à tela de login
api.interceptors.response.use(
  (resposta) => resposta,
  (erro) => {
    const url: string = erro.config?.url ?? '';
    if (erro.response?.status === 401 && !url.startsWith('/Auth/') && url !== '/Usuarios/me') {
      window.dispatchEvent(new Event('sessao-expirada'));
    }
    return Promise.reject(erro);
  }
);

export default api;
