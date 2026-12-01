export const IDADE_MINIMA_CONTA = 18;

export const somenteDigitos = (v: string) => v.replace(/\D/g, '');

export function mascaraCpf(v: string): string {
  const d = somenteDigitos(v).slice(0, 11);
  return d
    .replace(/^(\d{3})(\d)/, '$1.$2')
    .replace(/^(\d{3})\.(\d{3})(\d)/, '$1.$2.$3')
    .replace(/\.(\d{3})(\d{1,2})$/, '.$1-$2');
}

export function mascaraTelefone(v: string): string {
  const d = somenteDigitos(v).slice(0, 11);
  if (d.length <= 2) return d.length ? `(${d}` : '';
  if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
  if (d.length <= 10) return `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;
  return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
}

export function mascaraRg(v: string): string {
  return v.toUpperCase().replace(/[^0-9X.\-\s]/g, '').slice(0, 18);
}

export function cpfValido(cpf: string): boolean {
  const d = somenteDigitos(cpf);
  if (d.length !== 11 || /^(\d)\1{10}$/.test(d)) return false;
  const digito = (tam: number) => {
    let soma = 0;
    for (let i = 0; i < tam; i++) soma += Number(d[i]) * (tam + 1 - i);
    const resto = soma % 11;
    return resto < 2 ? 0 : 11 - resto;
  };
  return digito(9) === Number(d[9]) && digito(10) === Number(d[10]);
}

export function telefoneValido(tel: string): boolean {
  const d = somenteDigitos(tel);
  if (d.length !== 10 && d.length !== 11) return false;
  if (d[0] === '0' || d[1] === '0') return false;
  if (d.length === 11 && d[2] !== '9') return false;
  return true;
}

export function rgValido(rg: string): boolean {
  const n = rg.toUpperCase().replace(/[^0-9X]/g, '');
  return n.length >= 5 && n.length <= 14 && !n.slice(0, -1).includes('X');
}

/** Idade completa em anos a partir de uma data 'AAAA-MM-DD'. */
export function calcularIdade(nascimento: string, hoje = new Date()): number {
  const [a, m, d] = nascimento.split('-').map(Number);
  let idade = hoje.getFullYear() - a;
  const mes = hoje.getMonth() + 1;
  if (mes < m || (mes === m && hoje.getDate() < d)) idade--;
  return idade;
}

/** Data máxima de nascimento permitida (hoje menos 18 anos), no formato do input date. */
export function dataMaximaNascimento(hoje = new Date()): string {
  const limite = new Date(hoje.getFullYear() - IDADE_MINIMA_CONTA, hoje.getMonth(), hoje.getDate());
  const p = (n: number) => String(n).padStart(2, '0');
  return `${limite.getFullYear()}-${p(limite.getMonth() + 1)}-${p(limite.getDate())}`;
}

export function validarNascimento(nascimento: string): string | null {
  if (!nascimento) return 'Informe a data de nascimento.';
  const idade = calcularIdade(nascimento);
  if (Number.isNaN(idade) || idade > 120) return 'Informe uma data de nascimento válida.';
  if (idade < 0) return 'A data de nascimento não pode estar no futuro.';
  if (idade < IDADE_MINIMA_CONTA) return 'É necessário ter 18 anos ou mais para criar uma conta.';
  return null;
}

export function validarSenha(senha: string): string | null {
  if (senha.length < 8) return 'A senha deve ter pelo menos 8 caracteres.';
  if (!/[A-Z]/.test(senha) || !/[a-z]/.test(senha) || !/\d/.test(senha) || !/[^A-Za-z0-9]/.test(senha)) {
    return 'A senha deve conter letra maiúscula, letra minúscula, número e caractere especial.';
  }
  return null;
}

/** Valida os dados pessoais comuns ao cadastro por e-mail e ao cadastro via Google/Microsoft. */
export function validarDadosPessoais(d: {
  nomeCompleto: string; cpf: string; rg: string; telefone: string; dataNascimento: string;
}): string | null {
  const nome = d.nomeCompleto.trim();
  if (nome.length < 3 || !nome.includes(' ')) return 'Informe o nome completo (nome e sobrenome).';
  if (!cpfValido(d.cpf)) return 'CPF inválido.';
  if (!rgValido(d.rg)) return 'RG inválido.';
  if (!telefoneValido(d.telefone)) return 'Telefone inválido. Informe DDD + número.';
  return validarNascimento(d.dataNascimento);
}

export const formatarMoeda = (v: number) =>
  v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

export const TIPOS_FOTO = ['image/jpeg', 'image/png', 'image/webp'];
export const TAMANHO_MAXIMO_FOTO = 2 * 1024 * 1024;

export function validarFoto(arquivo: File): string | null {
  if (!TIPOS_FOTO.includes(arquivo.type)) return 'Envie uma imagem JPG, PNG ou WEBP.';
  if (arquivo.size > TAMANHO_MAXIMO_FOTO) return 'A imagem deve ter no máximo 2 MB.';
  return null;
}
