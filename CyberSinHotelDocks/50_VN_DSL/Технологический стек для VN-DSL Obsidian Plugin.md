# Технологический стек для VN-DSL Obsidian Plugin

## 🎯 Основной язык и среда выполнения

### **TypeScript** (Обязательно)
- **Причина**: Obsidian API написан на TypeScript, официальный sample plugin использует TypeScript 
- **Преимущества**: Строгая типизация для AST, автодополнение в IDE, безопасность при рефакторинге сложной логики парсера
- **Версия**: TypeScript 5.x+ (поддержка современных фич)

### **Node.js / Electron Runtime**
- Obsidian работает на Electron, поэтому плагин выполняется в Node.js среде
- Доступ к файловой системе через Obsidian API (не напрямую через Node.js `fs`)

---

## 🔧 Система сборки

### **esbuild** (Рекомендуется)
- **Причина**: Официальный sample plugin Obsidian использует esbuild 
- **Преимущества**: 
  - Молниеносная сборка (10-100x быстрее webpack)
  - Минимальный размер бандла
  - Простая конфигурация
- **Альтернатива**: **Vite** с плагином `@codewithcheese/vite-plugin-obsidian` для Hot Module Replacement 

### **Структура проекта**
```
/
├── src/
│   ├── main.ts              # Точка входа плагина
│   ├── parser/              # Лексер, парсер, expression parser
│   ├── linter/              # Линтер и валидаторы
│   ├── linker/              # Компоновщик сцен
│   ├── config/              # Загрузка config.yaml
│   ├── cm6/                 # Интеграция с CodeMirror 6
│   └── types/               # TypeScript интерфейсы (AST, DTO)
├── test/                    # Тесты
├── package.json
├── tsconfig.json
└── esbuild.config.mjs
```

---

## 📝 Редактор и синтаксическая подсветка

### **CodeMirror 6** (Обязательно)
Obsidian использует CodeMirror 6 для редактора , 

**Ключевые пакеты:**
- `@codemirror/language` - базовый API для языковых расширений
- `@codemirror/state` - управление состоянием редактора
- `@codemirror/view` - ViewPlugin для декораций и подсветки ошибок
- `@lezer/common` - работа с синтаксическими деревьями

**Интеграция:**
```typescript
// Регистрация CM6 расширения в плагине
this.registerEditorExtension(vnLanguageSupport);
```

### **Подход к парсингу в CM6**

**Вариант 1: Кастомныйный парсер** ⭐ (Рекомендуется)
- **Причина**: Ваш DSL имеет уникальную логику (стек индентов, fail-fast, контекстное разрешение имен)
- **Преимущества**: 
  - Полный контроль над error recovery
  - Оптимизация под конкретные сценарии
  - Проще отлаживать
- **Недостатки**: Больше кода

**Вариант 2: Lezer Parser**
- **Причина**: Нативный парсер для CodeMirror 6 , 
- **Преимущества**: Автоматическая интеграция с CM6, syntax highlighting из коробки
- **Недостатки**: 
  - Ограниченная гибкость для кастомной логики (стек индентов)
  - Сложнее реализовать fail-fast стратегию
  - Дерево Lezer менее удобно для линтера 

**Решение**: Используйте **кастомныйный парсер** для основной логики, но оберните его в CM6 `Language` для интеграции с редактором.

---

## 🧩 Парсер DSL

### **Ручная реализация** ⭐

Для индентационная структура + контекстное разрешение лучше написать парсер вручную:

**Структура:**
```typescript
class Lexer {
  tokenize(source: string): Token[]
}

class Parser {
  private indentStack: IndentStack;
  
  parse(tokens: Token[]): ASTNode[]
}

class ExpressionParser {
  parseExpression(tokens: Token[]): ExpressionAST
}
```


---

## 📄 Работа с YAML

### **js-yaml** ⭐ (Рекомендуется)

- **Причина**: Легковесный, быстрый, самый популярный выбор , 
- **Производительность**: Быстрее альтернатив 
- **Безопасность**: Используйте `yaml.load()` вместо `yaml.safeLoad()` для контроля

```typescript
import * as yaml from 'js-yaml';

const config = yaml.load(fs.readFileSync('config.yaml', 'utf8'));
```

**Решение**: **js-yaml** для производительности.

---

## ✅ Валидация и схемы

### **Zod** ⭐

Для валидации структуры `config.yaml` и AST:

```typescript
import { z } from 'zod';

const CommandArgSchema = z.object({
  name: z.string(),
  type: z.enum(['string', 'number', 'bool', 'character', 'variable']),
  optional: z.boolean().optional(),
  variadic: z.boolean().optional(),
});

const ConfigSchema = z.object({
  characters: z.array(z.string()),
  variables: z.record(z.union([
    z.literal('var'),
    z.literal('int'),
    z.object({ type: z.literal('enum'), values: z.array(z.string()) })
  ])),
  commands: z.record(CommandSchema)
});
```

---

## 🧪 Тестирование

### **Vitest** ⭐ (Рекомендуется)

- **Причина**: Быстрый, совместим с Jest API, нативная поддержка TypeScript , 
- **Интеграция**: Отлично работает с Vite/esbuild 

```typescript
import { describe, it, expect } from 'vitest';

describe('Lexer', () => {
  it('should tokenize indent correctly', () => {
    const tokens = lexer.tokenize('    Алиса\n        Привет');
    expect(tokens).toHaveLength(3);
  });
});
```

### **Альтернатива: Jest**
- Более зрелый ecosystem
- Есть `jest-environment-obsidian` для моков Obsidian API 
- Медленнее Vitest

**Решение**: **Vitest** для скорости и простоты.

---

## 📦 Дополнительные библиотеки

### **Lodash** (Опционально)
- Утилиты для работы с коллекциями (`_.groupBy`, `_.mapValues`)
- Deep clone, merge для AST трансформаций

### **EventEmitter** (Встроенный в Node.js)
- Для событийной модели (изменение config.yaml → перелинтовка)

### **Obsidian API** (Обязательно)
```typescript
import { Plugin, TFile, MarkdownView } from 'obsidian';

export default class VNPlugin extends Plugin {
  async onload() {
    // Регистрация команд, view plugins, code actions
  }
}
```

**Ключевые API:**
- `Vault` - работа с файлами
- `Workspace` - управление редакторами
- `MarkdownView` - доступ к текущему документу
- `Notice` - уведомления пользователю

---

## 🏗️ Архитектурные паттерны

### **Dependency Injection**
```typescript
class Linter {
  constructor(
    private registry: RegistryManager,
    private linker: Linker
  ) {}
}
```

### **Observer Pattern**
```typescript
// При изменении config.yaml
configManager.on('change', () => {
  registryManager.rebuild();
  linter.relintAllOpenFiles();
});
```

### **Strategy Pattern**
```typescript
// Разные стратегии валидации
interface ValidationStrategy {
  validate(node: ASTNode): Diagnostic[];
}
```

---

## 📊 Итоговая таблица стека

| Компонент | Технология | Версия | Причина выбора |
|-----------|-----------|--------|----------------|
| **Язык** | TypeScript | 5.x+ | Строгая типизация, Obsidian API |
| **Сборка** | esbuild | Latest | Быстрая сборка, официальный выбор |
| **Редактор** | CodeMirror 6 | 6.x | Нативная интеграция с Obsidian |
| **Парсер** | Ручная реализация | - | Гибкость, контроль над error recovery |
| **Expression Parser** | Chevrotain (опционально) | 12.x | Производительность, fault-tolerance |
| **YAML** | js-yaml | 4.x | Легковесный, быстрый |
| **Валидация** | Zod | 3.x | TypeScript-first, runtime проверки |
| **Тесты** | Vitest | 1.x+ | Быстрый, Jest-совместимый |
| **Утилиты** | Lodash | 4.x | Коллекции, deep operations |
