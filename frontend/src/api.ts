import axios from 'axios';

/** Endereço da API (pode ser trocado com REACT_APP_API_URL no arquivo .env). */
export const API_URL = process.env.REACT_APP_API_URL || 'http://localhost:5273/api';

/** Origem do backend (sem /api), usada para montar a URL das fotos de perfil. */
export const API_ORIGEM = API_URL.replace(/\/api\/?$/, '');

export const CHAVE_TOKEN = 'token';

const api = axios.create({
  baseURL: API_URL,
  timeout: 15000,
});

// Envia o token JWT em todas as requisições
api.interceptors.request.use((config) => {
  const token = localStorage.getItem(CHAVE_TOKEN);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

// Sessão expirada/inválida: avisa a aplicação para voltar à tela de login
api.interceptors.response.use(
  (resposta) => resposta,
  (erro) => {
    const url: string = erro.config?.url ?? '';
    if (erro.response?.status === 401 && !url.startsWith('/Auth/')) {
      window.dispatchEvent(new Event('sessao-expirada'));
    }
    return Promise.reject(erro);
  }
);

export default api;
