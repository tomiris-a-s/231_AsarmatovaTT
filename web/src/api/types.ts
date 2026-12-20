// Конвертер пакетов задач. Задание 3.
// Описания данных, которыми обмениваются интерфейс и сервер.

export type Role = 'User' | 'Admin';

export interface Right {
  from: string;
  to: string;
}

export interface User {
  userName: string;
  role: Role;
  rights: Right[];
  createdAt: string;
}

export interface LoginResponse {
  token: string;
  user: User;
}

export interface Format {
  format: string;
  canRead: boolean;
  canWrite: boolean;
  plugin: string;
}

export interface Module {
  name: string;
  version: string;
  description: string;
  file: string;
  reads: string[];
  writes: string[];
  loadedAt: string;
}

export interface ModuleError {
  file: string;
  error: string;
}

export interface Modules {
  directory: string;
  modules: Module[];
  failed: ModuleError[];
  formats: Format[];
}

export interface Group {
  id: string;
  points: number | null;
  testCount: number;
  requires: string[];
}

export interface PackageSummary {
  format: string;
  title?: string;
  shortName?: string;
  author?: string;
  language?: string;
  revision?: string;
  url?: string;
  timeLimitMs?: number;
  memoryLimitBytes?: number;
  writeLimitBytes?: number;
  inputFile: string;
  outputFile: string;
  isInteractive: boolean;
  testCount: number;
  testsWithFiles: number;
  testsWithAnswers: number;
  groups: Group[];
  checker?: string;
  solutionCount: number;
  statementCount: number;
  sampleCount: number;
  keywords: string[];
  notes: Record<string, string>;
  fileCount: number;
}

export interface Package {
  id: string;
  fileName: string;
  sizeBytes: number;
  owner: string;
  uploadedAt: string;
  isValid: boolean;
  format?: string;
  errors: string[];
  warnings: string[];
  summary?: PackageSummary;
}

export interface Target {
  format: string;
  allowed: boolean;
  reason?: string;
}

export interface Conversion {
  id: string;
  packageId: string;
  fromFormat: string;
  toFormat: string;
  fileName: string;
  sizeBytes: number;
  createdAt: string;
  warnings: string[];
}

export interface ConvertResponse {
  conversion: Conversion;
  messages: string[];
}
