import { render, screen } from '@testing-library/react';
import App from './App';
import api from './api';
import { cpfValido, calcularIdade, mascaraCpf, mascaraTelefone, telefoneValido, validarNascimento, validarSenha } from './utils/validacoes';

jest.mock('./api', () => ({
  __esModule: true,
  // Sem sessão: /Auth/sessao responde { usuario: null }
  default: {
    get: jest.fn(),
    post: jest.fn(),
    interceptors: { request: { use: jest.fn() }, response: { use: jest.fn() } },
  },
  API_URL: 'http://localhost:5273/api',
  API_ORIGEM: 'http://localhost:5273',
}));
jest.mock('@azure/msal-browser', () => ({ PublicClientApplication: jest.fn() }));

beforeEach(() => {
  localStorage.clear();
  (api.get as jest.Mock).mockResolvedValue({ data: { usuario: null } });
});

test('o token de sessão nunca é guardado no navegador', async () => {
  render(<App />);
  await screen.findByRole('heading', { name: 'Bem-vindo(a) de volta' });
  expect(Object.keys(localStorage).filter((k) => k !== 'modoEscuro')).toEqual([]);
});

test('sem sessão, exibe a tela de login', async () => {
  render(<App />);
  expect(await screen.findByRole('heading', { name: 'Bem-vindo(a) de volta' })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Cadastre-se' })).toBeInTheDocument();
});

describe('validações', () => {
  test('CPF', () => {
    expect(cpfValido('529.982.247-25')).toBe(true);
    expect(cpfValido('529.982.247-24')).toBe(false);
    expect(cpfValido('111.111.111-11')).toBe(false);
    expect(mascaraCpf('52998224725')).toBe('529.982.247-25');
  });

  test('telefone', () => {
    expect(telefoneValido('(11) 91234-5678')).toBe(true);
    expect(telefoneValido('(11) 3123-4567')).toBe(true);
    expect(telefoneValido('(11) 81234-5678')).toBe(false);
    expect(telefoneValido('1234')).toBe(false);
    expect(mascaraTelefone('11912345678')).toBe('(11) 91234-5678');
  });

  test('idade mínima de 18 anos', () => {
    const hoje = new Date(2026, 10, 30);
    expect(calcularIdade('2008-11-30', hoje)).toBe(18);
    expect(calcularIdade('2008-12-01', hoje)).toBe(17);
    expect(validarNascimento('2099-01-01')).toMatch(/futuro/);
    expect(validarNascimento('2015-01-01')).toMatch(/18 anos/);
    expect(validarNascimento('1990-05-10')).toBeNull();
  });

  test('senha forte', () => {
    expect(validarSenha('abc')).not.toBeNull();
    expect(validarSenha('Senha1234')).not.toBeNull();
    expect(validarSenha('Senha@1234')).toBeNull();
  });
});
