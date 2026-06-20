var __defProp = Object.defineProperty;
var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
var __getOwnPropNames = Object.getOwnPropertyNames;
var __hasOwnProp = Object.prototype.hasOwnProperty;
var __export = (target, all) => {
  for (var name in all)
    __defProp(target, name, { get: all[name], enumerable: true });
};
var __copyProps = (to, from, except, desc) => {
  if (from && typeof from === "object" || typeof from === "function") {
    for (let key of __getOwnPropNames(from))
      if (!__hasOwnProp.call(to, key) && key !== except)
        __defProp(to, key, { get: () => from[key], enumerable: !(desc = __getOwnPropDesc(from, key)) || desc.enumerable });
  }
  return to;
};
var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);

// src/main.ts
var main_exports = {};
__export(main_exports, {
  default: () => VNDslPlugin
});
module.exports = __toCommonJS(main_exports);
var import_obsidian2 = require("obsidian");

// src/utils/logger.ts
var logger = {
  debug: (module2, ...args) => {
    const isDebug = typeof window !== "undefined" && window.VN_DSL_DEBUG;
    if (isDebug) {
      console.debug(`[VN-DSL:${module2}]`, ...args);
    }
  },
  error: (module2, ...args) => console.error(`[VN-DSL:${module2}]`, ...args)
};

// src/config/registry-manager.ts
var RegistryManager = class {
  constructor() {
    this.registries = {
      commands: /* @__PURE__ */ new Map(),
      characters: /* @__PURE__ */ new Set(),
      variables: /* @__PURE__ */ new Map()
    };
  }
  /**
   * 👇 Загружает конфигурацию напрямую из памяти (настроек плагина)
   */
  loadFromSettings(settings) {
    logger.debug("RegistryManager", "Loading registries from plugin settings...");
    this.clear();
    if (Array.isArray(settings.characters)) {
      for (const char of settings.characters) {
        if (typeof char === "string" && char.trim()) {
          this.registries.characters.add(char.trim());
        }
      }
    }
    if (settings.variables && typeof settings.variables === "object") {
      for (const [name, type] of Object.entries(settings.variables)) {
        this.registries.variables.set(name, { name, type });
      }
    }
    if (settings.commands && typeof settings.commands === "object") {
      for (const [name, def] of Object.entries(settings.commands)) {
        const cmdDef = def;
        this.registries.commands.set(name, {
          name,
          description: cmdDef.description || "",
          category: cmdDef.category || "builtin",
          args: cmdDef.args || []
        });
      }
    }
    logger.debug("RegistryManager", "Registries successfully rebuilt", {
      commands: this.registries.commands.size,
      characters: this.registries.characters.size,
      variables: this.registries.variables.size
    });
  }
  /**
   * Возвращает все реестры
   */
  getRegistries() {
    return this.registries;
  }
  /**
   * Быстрый поиск команды по имени
   */
  getCommand(name) {
    const normalized = name.toLowerCase();
    for (const [key, value] of this.registries.commands.entries()) {
      if (key.toLowerCase() === normalized) {
        return value;
      }
    }
    return void 0;
  }
  /**
   * Проверяет существование персонажа
   */
  hasCharacter(name) {
    const normalized = name.toLowerCase();
    for (const char of this.registries.characters) {
      if (char.toLowerCase() === normalized) return true;
    }
    return false;
  }
  /**
   * Получает определение переменной
   */
  getVariable(name) {
    const cleanTarget = name.replace(":", ".").replace(/\s+/g, "").toLowerCase();
    for (const [key, value] of this.registries.variables.entries()) {
      const cleanKey = key.replace(/\s+/g, "").toLowerCase();
      if (cleanKey === cleanTarget) {
        return value;
      }
    }
    return void 0;
  }
  /**
   * Очищает все реестры
   */
  clear() {
    this.registries.commands.clear();
    this.registries.characters.clear();
    this.registries.variables.clear();
  }
};

// src/linker/linker.ts
var Linker = class {
  constructor() {
    this.scenes = /* @__PURE__ */ new Map();
    this.anchors = /* @__PURE__ */ new Map();
    this.errors = [];
  }
  /**
   * Добавляет сцену в контекст компоновщика
   */
  addScene(scene) {
    this.scenes.set(scene.sceneId, scene);
    const sceneAnchors = /* @__PURE__ */ new Set();
    this.collectAnchors(scene.children, sceneAnchors, scene.sceneId);
    this.anchors.set(scene.sceneId, sceneAnchors);
  }
  /**
   * Рекурсивно собирает все якоря из AST и отлавливает дубликаты
   */
  collectAnchors(nodes, anchors, sceneId) {
    for (const node of nodes) {
      if (node.type === "Anchor" /* Anchor */) {
        const name = node.name;
        if (anchors.has(name)) {
          this.errors.push({
            code: "E_DUPLICATE_ANCHOR",
            message: `\u0414\u0443\u0431\u043B\u0438\u043A\u0430\u0442 \u044F\u043A\u043E\u0440\u044F "^${name}" \u0432 \u0441\u0446\u0435\u043D\u0435 "${sceneId}"`,
            sceneId,
            line: node.line
          });
        } else {
          anchors.add(name);
        }
      }
      if (node.children) {
        this.collectAnchors(node.children, anchors, sceneId);
      }
    }
  }
  /**
   * Возвращает все якоря сцены
   */
  getAnchors(sceneId) {
    return this.anchors.get(sceneId) || /* @__PURE__ */ new Set();
  }
  /**
   * Валидирует все связи между сценами
   */
  validate() {
    const collectionErrors = this.errors.filter((e) => e.code === "E_DUPLICATE_ANCHOR");
    this.errors = [...collectionErrors];
    this.autoGenerateAnchors();
    for (const [sceneId, scene] of this.scenes.entries()) {
      this.validateLinks(scene.children, sceneId);
    }
    return this.errors;
  }
  /**
   * Проходит по всем сценам и генерирует авто-якоря для точек входа
   */
  autoGenerateAnchors() {
    for (const [sceneId, scene] of this.scenes.entries()) {
      this.findJumpTargets(scene.children, sceneId);
    }
  }
  /**
   * Ищет все Jump/Call ноды и создает авто-якоря в целевых сценах
   */
  findJumpTargets(nodes, fromSceneId) {
    for (const node of nodes) {
      if (node.type === "Jump" /* Jump */ || node.type === "Call" /* Call */) {
        const target = node.target;
        let targetSceneId;
        let targetAnchor;
        if (target.startsWith("^")) {
          targetSceneId = fromSceneId;
          targetAnchor = target.substring(1);
        } else if (target.includes("^")) {
          const parts = target.split("^");
          targetSceneId = parts[0];
          targetAnchor = parts[1];
        } else {
          targetSceneId = target;
        }
        if (!targetAnchor && this.scenes.has(targetSceneId)) {
          const targetAnchors = this.anchors.get(targetSceneId);
          const autoAnchorName = `auto_${targetSceneId}_start`;
          if (!targetAnchors.has(autoAnchorName)) {
            targetAnchors.add(autoAnchorName);
          }
        }
      }
      if (node.children) {
        this.findJumpTargets(node.children, fromSceneId);
      }
    }
  }
  /**
   * Рекурсивно проверяет все Jump/Call ноды
   */
  validateLinks(nodes, sceneId) {
    for (const node of nodes) {
      if (node.type === "Jump" /* Jump */ || node.type === "Call" /* Call */ || node.type === "ChoiceOption" /* ChoiceOption */) {
        const target = node.target;
        this.validateLink(target, sceneId, node.line);
      }
      if (node.type === "Choice" /* Choice */) {
        const choice = node;
        for (const option of choice.options) {
          this.validateLink(option.target, sceneId, option.line);
        }
      }
      if (node.children) {
        this.validateLinks(node.children, sceneId);
      }
    }
  }
  /**
   * Валидирует одну ссылку
   */
  validateLink(target, fromSceneId, line) {
    let targetSceneId;
    let targetAnchor;
    if (target.startsWith("^")) {
      targetSceneId = fromSceneId;
      targetAnchor = target.substring(1);
    } else if (target.includes("^")) {
      const parts = target.split("^");
      targetSceneId = parts[0];
      targetAnchor = parts[1];
    } else {
      targetSceneId = target;
    }
    if (!this.scenes.has(targetSceneId)) {
      this.errors.push({
        code: "E_BROKEN_LINK",
        message: `\u0421\u0446\u0435\u043D\u0430 "${targetSceneId}" \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u0430`,
        sceneId: fromSceneId,
        line
      });
      return;
    }
    if (targetAnchor) {
      const anchors = this.anchors.get(targetSceneId);
      if (!anchors || !anchors.has(targetAnchor)) {
        this.errors.push({
          code: "E_BROKEN_ANCHOR",
          message: `\u042F\u043A\u043E\u0440\u044C "^${targetAnchor}" \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D \u0432 \u0441\u0446\u0435\u043D\u0435 "${targetSceneId}"`,
          sceneId: fromSceneId,
          line
        });
      }
    }
  }
  /**
   * Разрешает все ссылки в индексы нод
   */
  resolveLinks() {
    const resolved = [];
    for (const [fromSceneId, scene] of this.scenes.entries()) {
      this.resolveLinksInNodes(scene.children, fromSceneId, resolved);
    }
    return resolved;
  }
  resolveLinksInNodes(nodes, fromSceneId, resolved) {
    for (const node of nodes) {
      if (node.type === "Jump" /* Jump */ || node.type === "Call" /* Call */) {
        const target = node.target;
        const link = this.resolveSingleLink(target, fromSceneId);
        if (link) {
          resolved.push(link);
        }
      }
      if (node.children) {
        this.resolveLinksInNodes(node.children, fromSceneId, resolved);
      }
    }
  }
  resolveSingleLink(target, fromSceneId) {
    let targetSceneId;
    let targetAnchor;
    if (target.startsWith("^")) {
      targetSceneId = fromSceneId;
      targetAnchor = target;
    } else if (target.includes("^")) {
      const parts = target.split("^");
      targetSceneId = parts[0];
      targetAnchor = "^" + parts[1];
    } else {
      targetSceneId = target;
    }
    if (!this.scenes.has(targetSceneId)) {
      return null;
    }
    return {
      fromSceneId,
      toSceneId: targetSceneId,
      anchor: targetAnchor
    };
  }
  getContext() {
    return {
      scenes: this.scenes,
      anchors: this.anchors
    };
  }
  clear() {
    this.scenes.clear();
    this.anchors.clear();
    this.errors = [];
  }
};

// src/parser/lexer.ts
var Lexer = class {
  constructor(source) {
    this.source = source;
    this.tokens = [];
    this.frontmatterEndLine = -1;
    this.lines = source.replace(/\r\n/g, "\n").split("\n");
  }
  tokenize() {
    this.tokens = [];
    this.frontmatterEndLine = this.detectFrontmatter();
    const processedLines = this.preprocessLineContinuation();
    for (let i = 0; i < processedLines.length; i++) {
      const item = processedLines[i];
      if (item.lineIndex < this.frontmatterEndLine) continue;
      this.tokenizeLine(item.text, item.lineIndex + 1);
    }
    this.tokens.push({
      type: "EOF" /* EOF */,
      value: "",
      line: this.lines.length + 1,
      col: 1,
      indentLevel: 0
    });
    return this.tokens;
  }
  /**
   * Склеивает строки, оканчивающиеся на `\`, со следующими.
   * Сохраняет оригинальный номер строки для диагностики ошибок.
   */
  preprocessLineContinuation() {
    const result = [];
    let i = 0;
    while (i < this.lines.length) {
      let combinedText = this.lines[i];
      const startLineIndex = i;
      while (combinedText.trimEnd().endsWith("\\") && i + 1 < this.lines.length) {
        i++;
        const nextLine = this.lines[i];
        const trimmedNext = nextLine.replace(/^ +/, "");
        combinedText = combinedText.trimEnd().slice(0, -1).trimEnd() + " " + trimmedNext;
      }
      result.push({ text: combinedText, lineIndex: startLineIndex });
      i++;
    }
    return result;
  }
  detectFrontmatter() {
    let firstContentLine = -1;
    for (let i = 0; i < this.lines.length; i++) {
      if (this.lines[i].trim().length > 0) {
        firstContentLine = i;
        break;
      }
    }
    if (firstContentLine === -1 || this.lines[firstContentLine].trim() !== "---") {
      return 0;
    }
    for (let i = firstContentLine + 1; i < this.lines.length; i++) {
      if (this.lines[i].trim() === "---") {
        logger.debug("Lexer", `Frontmatter: ${firstContentLine + 1} to ${i + 1}`);
        return i + 1;
      }
    }
    return 0;
  }
  tokenizeLine(line, lineNum) {
    line = line.replace(/[\u00A0\u2000-\u200B\u202F\u205F\u3000]/g, " ");
    const firstLineOfToken = line.split("\n")[0];
    if (firstLineOfToken.includes("	")) {
      this.tokens.push({
        type: "TabCharacter" /* TabCharacter */,
        value: "Tab found",
        line: lineNum,
        col: firstLineOfToken.indexOf("	") + 1,
        indentLevel: 0
      });
      return;
    }
    const match = firstLineOfToken.match(/^( +)/);
    const spaces = match ? match[1].length : 0;
    const indentLevel = spaces === 0 ? 0 : Math.max(1, Math.floor(spaces / 4));
    let cleanLine = line.replace(/%%.*?%%/g, "").trim();
    if (!cleanLine) return;
    this.tokens.push({
      type: "Line" /* Line */,
      value: cleanLine,
      line: lineNum,
      col: spaces + 1,
      indentLevel
    });
  }
};

// src/parser/parser.ts
var Parser = class {
  constructor(tokens, context = {}) {
    this.pos = 0;
    this.currentCommand = null;
    this.tokens = tokens;
    this.context = context;
  }
  parse() {
    const scene = {
      type: "Scene" /* Scene */,
      sceneId: "",
      line: 1,
      col: 1,
      indentLevel: 0,
      children: []
    };
    while (!this.isAtEnd()) {
      const token = this.advance();
      if (token.type === "TabCharacter" /* TabCharacter */) {
        scene.children.push(this.createErrorNode(token, "E_TAB_CHARACTER: \u0418\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0439\u0442\u0435 \u043F\u0440\u043E\u0431\u0435\u043B\u044B \u0432\u043C\u0435\u0441\u0442\u043E \u0442\u0430\u0431\u043E\u0432"));
        this.currentCommand = null;
        continue;
      }
      if (token.type === "Line" /* Line */) {
        if (token.indentLevel === 0) {
          this.currentCommand = this.parseRootLine(token);
          if (this.currentCommand) {
            scene.children.push(this.currentCommand);
          }
        } else {
          if (this.currentCommand) {
            this.appendPendingChild(this.currentCommand, token);
          } else {
            scene.children.push(this.createErrorNode(token, "E_ORPHAN_ARGUMENT: \u0421\u0442\u0440\u043E\u043A\u0430 \u0441 \u043E\u0442\u0441\u0442\u0443\u043F\u043E\u043C \u043D\u0435 \u043F\u0440\u0438\u0432\u044F\u0437\u0430\u043D\u0430 \u043A \u043A\u043E\u043C\u0430\u043D\u0434\u0435"));
          }
        }
      }
    }
    return scene;
  }
  /**
   * Разбор корневой строки (уровень отступа 0)
   */
  parseRootLine(token) {
    var _a;
    const text = token.value.trim();
    const lowerText = text.toLowerCase();
    if (text.startsWith("^")) {
      return {
        type: "Anchor" /* Anchor */,
        name: text.substring(1).trim(),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel
      };
    }
    if (text.startsWith("(") && text.endsWith(")")) {
      return {
        type: "Guard" /* Guard */,
        condition: text.slice(1, -1).trim(),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel
      };
    }
    if (text.startsWith("![[") && text.endsWith("]]")) {
      const inner = text.slice(3, -2).trim();
      const { target, displayText } = this.parseWikilink(inner);
      const isImage = /\.(png|jpg|jpeg|webp|gif|bmp)$/i.test(target);
      if (isImage) {
        const argumentNode = {
          type: "Text" /* Text */,
          value: target,
          line: token.line,
          col: token.col + 3,
          indentLevel: token.indentLevel + 1
        };
        return {
          type: "Command" /* Command */,
          name: "\u0418\u0437\u043E\u0431\u0440\u0430\u0436\u0435\u043D\u0438\u0435",
          args: [argumentNode],
          line: token.line,
          col: token.col,
          indentLevel: token.indentLevel,
          children: [argumentNode]
        };
      }
      return {
        type: "Call" /* Call */,
        target,
        displayText,
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel
      };
    }
    if (text.startsWith("[[") && text.endsWith("]]")) {
      const inner = text.slice(2, -2).trim();
      const { target, displayText } = this.parseWikilink(inner);
      return {
        type: "Jump" /* Jump */,
        target,
        displayText,
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel
      };
    }
    if (lowerText === "\u0435\u0441\u043B\u0438" || lowerText.startsWith("\u0435\u0441\u043B\u0438 ") || lowerText === "if" || lowerText.startsWith("if ")) {
      let cond = "";
      if (lowerText.startsWith("\u0435\u0441\u043B\u0438 ")) {
        cond = text.substring(5).trim();
      } else if (lowerText.startsWith("if ")) {
        cond = text.substring(3).trim();
      }
      return {
        type: "If" /* If */,
        condition: this.cleanParentheses(cond),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel,
        children: [],
        thenBranch: []
      };
    }
    if (lowerText === "\u0438\u043D\u0430\u0447\u0435_\u0435\u0441\u043B\u0438" || lowerText.startsWith("\u0438\u043D\u0430\u0447\u0435_\u0435\u0441\u043B\u0438 ") || lowerText === "\u0438\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438" || lowerText.startsWith("\u0438\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438 ") || lowerText === "else if" || lowerText.startsWith("else if ") || lowerText === "elif" || lowerText.startsWith("elif ")) {
      let cond = "";
      if (lowerText.startsWith("\u0438\u043D\u0430\u0447\u0435_\u0435\u0441\u043B\u0438 ")) {
        cond = text.substring(11).trim();
      } else if (lowerText.startsWith("\u0438\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438 ")) {
        cond = text.substring(11).trim();
      } else if (lowerText.startsWith("else if ")) {
        cond = text.substring(8).trim();
      } else if (lowerText.startsWith("elif ")) {
        cond = text.substring(5).trim();
      }
      return {
        type: "ElseIf" /* ElseIf */,
        condition: this.cleanParentheses(cond),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel,
        children: [],
        thenBranch: []
      };
    }
    if (lowerText === "\u0438\u043D\u0430\u0447\u0435" || lowerText === "else") {
      return {
        type: "Else" /* Else */,
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel,
        children: [],
        thenBranch: []
      };
    }
    const incDecMatch = text.match(/^([a-zA-Zа-яА-Я_][a-zA-Zа-яА-Я0-9_.:\s]*)\s*(\+\+|--)$/);
    if (incDecMatch) {
      const rawVar = incDecMatch[1].trim();
      return {
        type: "Assignment" /* Assignment */,
        variable: this.normalizeVariableName(rawVar),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel,
        operator: incDecMatch[2].trim()
      };
    }
    const assignMatch = text.match(/^(?:set\s+)?([a-zA-Zа-яА-Я_][a-zA-Zа-яА-Я0-9_.:\s]*)\s*(=|\+=|-=|\*=|\/=)\s*(.+)$/);
    if (assignMatch) {
      const rawVar = assignMatch[1].trim();
      return {
        type: "Assignment" /* Assignment */,
        variable: this.normalizeVariableName(rawVar),
        operator: assignMatch[2].trim(),
        value: assignMatch[3].trim(),
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel
      };
    }
    if (text.startsWith("-") || text.startsWith("*")) {
      return this.parseChoiceOption(text, token.line, token.col, token.indentLevel);
    }
    const firstSpaceIdx = text.indexOf(" ");
    const firstWord = firstSpaceIdx === -1 ? text : text.substring(0, firstSpaceIdx);
    const restOfLine = firstSpaceIdx === -1 ? "" : text.substring(firstSpaceIdx + 1).trim();
    if (this.isCharacter(firstWord)) {
      return {
        type: "Dialog" /* Dialog */,
        character: firstWord,
        text: restOfLine,
        line: token.line,
        col: token.col,
        indentLevel: token.indentLevel,
        children: []
      };
    }
    const cmdNode = {
      type: "Command" /* Command */,
      name: firstWord,
      args: [],
      line: token.line,
      col: token.col,
      indentLevel: token.indentLevel,
      children: []
    };
    if (restOfLine) {
      (_a = cmdNode.children) == null ? void 0 : _a.push({
        type: "Text" /* Text */,
        value: restOfLine,
        line: token.line,
        col: token.col + firstWord.length + 1,
        indentLevel: token.indentLevel + 1
      });
    }
    return cmdNode;
  }
  /**
   * Логика разбора вложенных аргументов (отступы > 0)
   */
  appendPendingChild(parent, token) {
    const text = token.value.trim();
    if ((parent.type === "If" /* If */ || parent.type === "ElseIf" /* ElseIf */) && !parent.condition) {
      if (this.isConditionExpression(text)) {
        parent.condition = this.cleanParentheses(text);
        return;
      }
    }
    const isChoiceOption = text.startsWith("-") || text.startsWith("*") || text.startsWith("[[") || text.startsWith("(");
    const childNode = isChoiceOption ? this.parseChoiceOption(text, token.line, token.col, token.indentLevel) : {
      type: "Text" /* Text */,
      value: token.value,
      line: token.line,
      col: token.col,
      indentLevel: token.indentLevel
    };
    if (parent.children) {
      parent.children.push(childNode);
    } else {
      parent.children = [childNode];
    }
    if ("thenBranch" in parent) {
      const branchParent = parent;
      if (branchParent.thenBranch) {
        branchParent.thenBranch.push(childNode);
      } else {
        branchParent.thenBranch = [childNode];
      }
    }
  }
  /**
   * Разбор интерактивной опции перехода (ChoiceOption)
   */
  parseChoiceOption(rawText, line, col, indent) {
    let clean = rawText.replace(/^[-*]\s*/, "").trim();
    let condition;
    const condMatch = clean.match(/\(([^)]+)\)$/);
    if (condMatch) {
      condition = condMatch[1].trim();
      clean = clean.substring(0, condMatch.index).trim();
    }
    let target = "";
    let optionText = "";
    const linkMatch = clean.match(/\[\[([^\]]+)\]\]/);
    if (linkMatch) {
      const innerLink = linkMatch[1];
      const parsed = this.parseWikilink(innerLink);
      target = parsed.target;
      if (parsed.displayText) {
        optionText = parsed.displayText;
      } else {
        const rest = clean.replace(linkMatch[0], "").trim();
        optionText = rest || parsed.target;
      }
    } else {
      target = clean;
      optionText = clean;
    }
    return {
      type: "ChoiceOption" /* ChoiceOption */,
      text: optionText,
      target,
      condition,
      line,
      col,
      indentLevel: indent
    };
  }
  // === Вспомогательные утилиты ===
  parseWikilink(inner) {
    const parts = inner.split("|");
    const target = parts[0].trim();
    const displayText = parts[1] ? parts[1].trim() : void 0;
    return { target, displayText };
  }
  cleanParentheses(expr) {
    if (expr.startsWith("(") && expr.endsWith(")")) {
      return expr.slice(1, -1).trim();
    }
    return expr;
  }
  /**
   * Безопасная и регистронезависимая проверка: является ли слово именем персонажа
   */
  isCharacter(name) {
    if (!this.context.characters) return false;
    const searchName = name.trim().toLowerCase();
    if (this.context.characters instanceof Set) {
      for (const char of this.context.characters) {
        if (typeof char === "string" && char.toLowerCase() === searchName) {
          return true;
        }
      }
      return false;
    }
    if (this.context.characters instanceof Map) {
      for (const char of this.context.characters.keys()) {
        if (typeof char === "string" && char.toLowerCase() === searchName) {
          return true;
        }
      }
      return false;
    }
    try {
      if (Array.isArray(this.context.characters)) {
        const charsArray = this.context.characters;
        return charsArray.some(
          (char) => typeof char === "string" && char.toLowerCase() === searchName
        );
      }
      if (typeof this.context.characters.has === "function") {
        return this.context.characters.has(name) || this.context.characters.has(searchName);
      }
    } catch (e) {
      console.error("[VN-DSL] \u041E\u0448\u0438\u0431\u043A\u0430 \u043F\u0440\u0438 \u0431\u0435\u0437\u043E\u043F\u0430\u0441\u043D\u043E\u0439 \u043F\u0440\u043E\u0432\u0435\u0440\u043A\u0435 \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0430:", e);
    }
    return false;
  }
  createErrorNode(token, message) {
    return {
      type: "Error" /* Error */,
      message,
      line: token.line,
      col: token.col,
      indentLevel: token.indentLevel
    };
  }
  /**
   * Проверяет, является ли строка выражением условия
   */
  isConditionExpression(text) {
    const clean = text.trim();
    if (/(==|!=|>=|<=|>|<)/.test(clean)) return true;
    if (/^[a-zA-Zа-яА-Я_][a-zA-Zа-яА-Я0-9_.:]*$/.test(clean)) {
      return !this.isCharacter(clean);
    }
    return false;
  }
  /**
   * Нормализует имя переменной, заменяя двоеточие на точку и удаляя пробелы
   */
  normalizeVariableName(rawName) {
    return rawName.replace(":", ".").replace(/\s+/g, "");
  }
  advance() {
    return this.tokens[this.pos++];
  }
  isAtEnd() {
    var _a;
    return ((_a = this.peek()) == null ? void 0 : _a.type) === "EOF" /* EOF */;
  }
  peek() {
    return this.tokens[this.pos];
  }
};

// src/parser/expression-parser.ts
var ExpressionParser = class {
  constructor() {
    this.tokens = [];
    this.pos = 0;
  }
  parse(input) {
    this.tokens = this.tokenize(input);
    this.pos = 0;
    const ast = this.parseExpression();
    if (this.peek().type !== 20 /* EOF */) {
      throw new Error(`E_EXPR_UNEXPECTED_TOKEN: \u041D\u0435\u043E\u0436\u0438\u0434\u0430\u043D\u043D\u044B\u0439 \u0442\u043E\u043A\u0435\u043D "${this.peek().raw}"`);
    }
    return ast;
  }
  // === МИНИ-ЛЕКСЕР ДЛЯ ВЫРАЖЕНИЙ ===
  tokenize(input) {
    const tokens = [];
    let i = 0;
    while (i < input.length) {
      const char = input[i];
      if (/\s/.test(char)) {
        i++;
        continue;
      }
      if (char === "(") {
        tokens.push({ type: 18 /* LParen */, value: "(", raw: char });
        i++;
        continue;
      }
      if (char === ")") {
        tokens.push({ type: 19 /* RParen */, value: ")", raw: char });
        i++;
        continue;
      }
      if (char === "+" && input[i + 1] !== "+") {
        tokens.push({ type: 4 /* Plus */, value: "+", raw: char });
        i++;
        continue;
      }
      if (char === "-" && input[i + 1] !== "-") {
        tokens.push({ type: 5 /* Minus */, value: "-", raw: char });
        i++;
        continue;
      }
      if (char === "*") {
        tokens.push({ type: 6 /* Star */, value: "*", raw: char });
        i++;
        continue;
      }
      if (char === "/") {
        tokens.push({ type: 7 /* Slash */, value: "/", raw: char });
        i++;
        continue;
      }
      if (char === "%") {
        tokens.push({ type: 8 /* Percent */, value: "%", raw: char });
        i++;
        continue;
      }
      if (char === "!" && input[i + 1] === "=") {
        tokens.push({ type: 10 /* Neq */, value: "!=", raw: "!=" });
        i += 2;
        continue;
      }
      if (char === "!") {
        tokens.push({ type: 17 /* Not */, value: "!", raw: char });
        i++;
        continue;
      }
      if (char === "=" && input[i + 1] === "=") {
        tokens.push({ type: 9 /* Eq */, value: "==", raw: "==" });
        i += 2;
        continue;
      }
      if (char === ">" && input[i + 1] === "=") {
        tokens.push({ type: 13 /* Gte */, value: ">=", raw: ">=" });
        i += 2;
        continue;
      }
      if (char === "<" && input[i + 1] === "=") {
        tokens.push({ type: 14 /* Lte */, value: "<=", raw: "<=" });
        i += 2;
        continue;
      }
      if (char === ">") {
        tokens.push({ type: 11 /* Gt */, value: ">", raw: char });
        i++;
        continue;
      }
      if (char === "<") {
        tokens.push({ type: 12 /* Lt */, value: "<", raw: char });
        i++;
        continue;
      }
      if (char === "&" && input[i + 1] === "&") {
        tokens.push({ type: 15 /* And */, value: "&&", raw: "&&" });
        i += 2;
        continue;
      }
      if (char === "|" && input[i + 1] === "|") {
        tokens.push({ type: 16 /* Or */, value: "||", raw: "||" });
        i += 2;
        continue;
      }
      if (char === '"' || char === "'") {
        const quote = char;
        let str = "";
        i++;
        while (i < input.length && input[i] !== quote) {
          str += input[i];
          i++;
        }
        if (input[i] !== quote) throw new Error("E_EXPR_UNCLOSED_STRING");
        i++;
        tokens.push({ type: 1 /* String */, value: str, raw: `"${str}"` });
        continue;
      }
      if (/[0-9]/.test(char)) {
        let num = "";
        while (i < input.length && /[0-9.]/.test(input[i])) {
          num += input[i];
          i++;
        }
        tokens.push({ type: 0 /* Number */, value: parseFloat(num), raw: num });
        continue;
      }
      if (/[a-zA-Zа-яА-Я_]/.test(char)) {
        let id = "";
        while (i < input.length) {
          const nextChar = input[i];
          if (/[a-zA-Zа-яА-Я0-9_.:]/.test(nextChar)) {
            id += nextChar === ":" ? "." : nextChar;
            i++;
          } else if (/\s/.test(nextChar)) {
            let tempI = i;
            while (tempI < input.length && /\s/.test(input[tempI])) {
              tempI++;
            }
            if (tempI < input.length && (input[tempI] === "." || input[tempI] === ":" || (id.includes(".") || id.includes(":")) && /[a-zA-Zа-яА-Я0-9_]/.test(input[tempI]))) {
              i = tempI;
            } else {
              break;
            }
          } else {
            break;
          }
        }
        if (id === "true" || id === "false") {
          tokens.push({ type: 2 /* Boolean */, value: id === "true", raw: id });
        } else {
          tokens.push({ type: 3 /* Identifier */, value: id, raw: id });
        }
        continue;
      }
      throw new Error(`E_EXPR_UNKNOWN_CHAR: \u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u0441\u0438\u043C\u0432\u043E\u043B "${char}"`);
    }
    tokens.push({ type: 20 /* EOF */, value: null, raw: "" });
    return tokens;
  }
  // === РЕКУРСИВНЫЙ СПУСК (С учетом приоритетов) ===
  parseExpression() {
    return this.parseOr();
  }
  parseOr() {
    let left = this.parseAnd();
    while (this.match(16 /* Or */)) {
      const right = this.parseAnd();
      left = { type: "Binary" /* Binary */, operator: "||", left, right };
    }
    return left;
  }
  parseAnd() {
    let left = this.parseEquality();
    while (this.match(15 /* And */)) {
      const right = this.parseEquality();
      left = { type: "Binary" /* Binary */, operator: "&&", left, right };
    }
    return left;
  }
  parseEquality() {
    let left = this.parseComparison();
    while (this.match(9 /* Eq */, 10 /* Neq */)) {
      const op = this.previous().value;
      const right = this.parseComparison();
      left = { type: "Binary" /* Binary */, operator: op, left, right };
    }
    return left;
  }
  parseComparison() {
    let left = this.parseTerm();
    while (this.match(11 /* Gt */, 12 /* Lt */, 13 /* Gte */, 14 /* Lte */)) {
      const op = this.previous().value;
      const right = this.parseTerm();
      left = { type: "Binary" /* Binary */, operator: op, left, right };
    }
    return left;
  }
  parseTerm() {
    let left = this.parseFactor();
    while (this.match(4 /* Plus */, 5 /* Minus */)) {
      const op = this.previous().value;
      const right = this.parseFactor();
      left = { type: "Binary" /* Binary */, operator: op, left, right };
    }
    return left;
  }
  parseFactor() {
    let left = this.parseUnary();
    while (this.match(6 /* Star */, 7 /* Slash */, 8 /* Percent */)) {
      const op = this.previous().value;
      const right = this.parseUnary();
      left = { type: "Binary" /* Binary */, operator: op, left, right };
    }
    return left;
  }
  parseUnary() {
    if (this.match(17 /* Not */, 5 /* Minus */)) {
      const op = this.previous().value;
      const right = this.parseUnary();
      return { type: "Unary" /* Unary */, operator: op, argument: right };
    }
    return this.parsePrimary();
  }
  parsePrimary() {
    if (this.match(0 /* Number */)) {
      return { type: "Literal" /* Literal */, value: this.previous().value, valueType: "number" };
    }
    if (this.match(1 /* String */)) {
      return { type: "Literal" /* Literal */, value: this.previous().value, valueType: "string" };
    }
    if (this.match(2 /* Boolean */)) {
      return { type: "Literal" /* Literal */, value: this.previous().value, valueType: "boolean" };
    }
    if (this.match(3 /* Identifier */)) {
      return { type: "Variable" /* Variable */, name: this.previous().value };
    }
    if (this.match(18 /* LParen */)) {
      const expr = this.parseExpression();
      if (!this.match(19 /* RParen */)) {
        throw new Error('E_EXPR_UNCLOSED_PAREN: \u041E\u0436\u0438\u0434\u0430\u043B\u0430\u0441\u044C \u0437\u0430\u043A\u0440\u044B\u0432\u0430\u044E\u0449\u0430\u044F \u0441\u043A\u043E\u0431\u043A\u0430 ")"');
      }
      return { type: "Group" /* Group */, expression: expr };
    }
    throw new Error(`E_EXPR_EXPECTED_VALUE: \u041E\u0436\u0438\u0434\u0430\u043B\u043E\u0441\u044C \u0437\u043D\u0430\u0447\u0435\u043D\u0438\u0435, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E "${this.peek().raw}"`);
  }
  // === УТИЛИТЫ ===
  match(...types2) {
    for (const type of types2) {
      if (this.check(type)) {
        this.advance();
        return true;
      }
    }
    return false;
  }
  check(type) {
    if (this.isAtEnd()) return false;
    return this.peek().type === type;
  }
  advance() {
    if (!this.isAtEnd()) this.pos++;
    return this.previous();
  }
  isAtEnd() {
    return this.peek().type === 20 /* EOF */;
  }
  peek() {
    return this.tokens[this.pos];
  }
  previous() {
    return this.tokens[this.pos - 1];
  }
};

// src/linter/type-checker.ts
var TypeChecker = class {
  constructor(registry) {
    this.registry = registry;
  }
  check(node) {
    const errors = [];
    this.resolveType(node, errors);
    return errors;
  }
  resolveType(node, errors) {
    switch (node.type) {
      case "Literal" /* Literal */:
        return node.valueType;
      case "Variable" /* Variable */:
        const varNode = node;
        const varDef = this.registry.getVariable(varNode.name);
        if (varNode.name.startsWith("temp.")) return "any";
        if (!varDef) {
          errors.push(`E_UNDECLARED_VARIABLE: \u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0430\u044F "${varNode.name}" \u043D\u0435 \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D\u0430 \u0432 config.yaml`);
          return "unknown";
        }
        if (varDef.type === "var") return "any";
        if (varDef.type === "int" || varDef.type === "float") return "number";
        if (varDef.type === "string") return "string";
        if (varDef.type === "bool") return "boolean";
        if (typeof varDef.type === "object" && varDef.type.type === "enum") return "string";
        return "unknown";
      case "Unary" /* Unary */:
        const unary = node;
        const argType = this.resolveType(unary.argument, errors);
        if (unary.operator === "!" && argType !== "boolean" && argType !== "any" && argType !== "unknown") {
          errors.push(`E_TYPE_MISMATCH: \u041E\u043F\u0435\u0440\u0430\u0442\u043E\u0440 "!" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 boolean, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${argType}`);
        }
        if (unary.operator === "-" && argType !== "number" && argType !== "any" && argType !== "unknown") {
          errors.push(`E_TYPE_MISMATCH: \u041E\u043F\u0435\u0440\u0430\u0442\u043E\u0440 "-" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 number, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${argType}`);
        }
        return argType === "any" ? "any" : unary.operator === "!" ? "boolean" : argType;
      case "Group" /* Group */:
        return this.resolveType(node.expression, errors);
      case "Binary" /* Binary */:
        const bin = node;
        const leftType = this.resolveType(bin.left, errors);
        const rightType = this.resolveType(bin.right, errors);
        if (leftType === "unknown" || rightType === "unknown" || leftType === "any" || rightType === "any") {
          return this.inferBinaryResult(bin.operator, leftType, rightType);
        }
        if (["+", "-", "*", "/", "%"].includes(bin.operator)) {
          if (bin.operator === "+") {
            if (!(leftType === "number" && rightType === "number" || leftType === "string" && rightType === "string")) {
              errors.push(`E_TYPE_MISMATCH: \u041E\u043F\u0435\u0440\u0430\u0442\u043E\u0440 "+" \u043D\u0435 \u043F\u043E\u0434\u0434\u0435\u0440\u0436\u0438\u0432\u0430\u0435\u0442\u0441\u044F \u0434\u043B\u044F \u0442\u0438\u043F\u043E\u0432 ${leftType} \u0438 ${rightType}`);
            }
          } else {
            if (leftType !== "number" || rightType !== "number") {
              errors.push(`E_TYPE_MISMATCH: \u041E\u043F\u0435\u0440\u0430\u0442\u043E\u0440 "${bin.operator}" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 number, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${leftType} \u0438 ${rightType}`);
            }
          }
        }
        if ([">", "<", ">=", "<="].includes(bin.operator)) {
          if (leftType !== rightType || leftType !== "number" && leftType !== "string") {
            errors.push(`E_TYPE_MISMATCH: \u041D\u0435\u043B\u044C\u0437\u044F \u0441\u0440\u0430\u0432\u043D\u0438\u0432\u0430\u0442\u044C ${leftType} \u0438 ${rightType} \u043E\u043F\u0435\u0440\u0430\u0442\u043E\u0440\u043E\u043C "${bin.operator}"`);
          }
        }
        if (["==", "!="].includes(bin.operator)) {
          if (leftType !== rightType) {
            errors.push(`E_TYPE_MISMATCH: \u041D\u0435\u043B\u044C\u0437\u044F \u0441\u0440\u0430\u0432\u043D\u0438\u0432\u0430\u0442\u044C \u0440\u0430\u0437\u043D\u044B\u0435 \u0442\u0438\u043F\u044B ${leftType} \u0438 ${rightType}`);
          }
        }
        if (["&&", "||"].includes(bin.operator)) {
          if (leftType !== "boolean" || rightType !== "boolean") {
            errors.push(`E_TYPE_MISMATCH: \u041B\u043E\u0433\u0438\u0447\u0435\u0441\u043A\u0438\u0435 \u043E\u043F\u0435\u0440\u0430\u0442\u043E\u0440\u044B \u0442\u0440\u0435\u0431\u0443\u044E\u0442 boolean, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${leftType} \u0438 ${rightType}`);
          }
        }
        return this.inferBinaryResult(bin.operator, leftType, rightType);
      default:
        return "unknown";
    }
  }
  inferBinaryResult(op, left, right) {
    if (["==", "!=", ">", "<", ">=", "<=", "&&", "||"].includes(op)) return "boolean";
    if (op === "+") {
      if (left === "string" || right === "string") return "string";
      return "number";
    }
    return "number";
  }
};

// src/linter/linter.ts
var Linter = class {
  constructor(registryManager, linker) {
    this.registryManager = registryManager;
    this.linker = linker;
  }
  lint(source, sceneId) {
    const diagnostics = [];
    const registries = this.registryManager.getRegistries();
    logger.debug("Linter", `Linting scene: ${sceneId}`);
    const lexer = new Lexer(source);
    let tokens = [];
    try {
      tokens = lexer.tokenize();
      for (const token of tokens) {
        if (token.type === "TabCharacter" /* TabCharacter */) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_TAB_CHARACTER",
            message: "\u0418\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0439\u0442\u0435 4 \u043F\u0440\u043E\u0431\u0435\u043B\u0430 \u0432\u043C\u0435\u0441\u0442\u043E Tab",
            line: token.line,
            col: token.col,
            source: "lexer",
            quickFix: {
              description: "\u0417\u0430\u043C\u0435\u043D\u0438\u0442\u044C Tab \u043D\u0430 4 \u043F\u0440\u043E\u0431\u0435\u043B\u0430",
              apply: (text) => text.replace(/\t/g, "    ")
            }
          });
        }
        if (token.type === "Line" /* Line */) {
          const spaces = token.col - 1;
          if (spaces > 0 && spaces % 4 !== 0) {
            const recommendedSpaces = Math.round(spaces / 4) * 4;
            diagnostics.push({
              severity: "warning" /* Warning */,
              // Мягкое желтое предупреждение
              code: "W_BAD_INDENTATION",
              message: `\u041D\u0435\u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u043D\u044B\u0439 \u043E\u0442\u0441\u0442\u0443\u043F: ${spaces} \u043F\u0440\u043E\u0431\u0435\u043B\u043E\u0432. \u0420\u0435\u043A\u043E\u043C\u0435\u043D\u0434\u0443\u0435\u0442\u0441\u044F \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u0442\u044C \u043E\u0442\u0441\u0442\u0443\u043F\u044B, \u043A\u0440\u0430\u0442\u043D\u044B\u0435 4 \u043F\u0440\u043E\u0431\u0435\u043B\u0430\u043C (\u043D\u0430\u043F\u0440\u0438\u043C\u0435\u0440, ${recommendedSpaces} ${recommendedSpaces === 4 ? "\u043F\u0440\u043E\u0431\u0435\u043B\u0430" : "\u043F\u0440\u043E\u0431\u0435\u043B\u043E\u0432"})`,
              line: token.line,
              col: 1,
              // Подсвечиваем начало строки волнистой линией
              source: "linter",
              quickFix: {
                description: `\u0412\u044B\u0440\u043E\u0432\u043D\u044F\u0442\u044C \u043E\u0442\u0441\u0442\u0443\u043F \u0434\u043E ${recommendedSpaces} \u043F\u0440\u043E\u0431\u0435\u043B\u043E\u0432`,
                apply: (text) => {
                  const lines = text.split("\n");
                  const targetLine = lines[token.line - 1];
                  const cleanText = targetLine.trim();
                  lines[token.line - 1] = " ".repeat(recommendedSpaces) + cleanText;
                  return lines.join("\n");
                }
              }
            });
          }
        }
      }
    } catch (error) {
      diagnostics.push({
        severity: "error" /* Error */,
        code: "E_LEXER_FATAL",
        message: `\u041E\u0448\u0438\u0431\u043A\u0430 \u043B\u0435\u043A\u0441\u0435\u0440\u0430: ${error}`,
        line: 1,
        col: 1,
        source: "lexer"
      });
      return diagnostics;
    }
    const parser = new Parser(tokens, { characters: registries.characters });
    let ast;
    try {
      ast = parser.parse();
      ast.sceneId = sceneId;
      this.collectErrorNodes(ast.children || [], diagnostics);
    } catch (error) {
      diagnostics.push({
        severity: "error" /* Error */,
        code: "E_PARSER_FATAL",
        message: `\u041E\u0448\u0438\u0431\u043A\u0430 \u043F\u0430\u0440\u0441\u0435\u0440\u0430: ${error}`,
        line: 1,
        col: 1,
        source: "parser"
      });
      return diagnostics;
    }
    const exprParser = new ExpressionParser();
    const typeChecker = new TypeChecker(this.registryManager);
    this.checkExpressions(ast.children || [], exprParser, typeChecker, diagnostics);
    this.checkSemantics(ast.children || [], registries, diagnostics);
    this.checkIfChain(ast.children || [], diagnostics);
    this.checkInterpolation(ast.children || [], diagnostics);
    if (diagnostics.length > 0 && tokens.length > 0) {
      console.groupCollapsed(`\u{1F50D} [VN-DSL] \u0414\u0435\u0442\u0430\u043B\u044C\u043D\u044B\u0439 \u0440\u0430\u0437\u0431\u043E\u0440 \u043E\u0448\u0438\u0431\u043E\u043A (${diagnostics.length} \u0448\u0442.)`);
      const errorLines = new Set(diagnostics.map((d) => d.line));
      const tokensByLine = /* @__PURE__ */ new Map();
      for (const t of tokens) {
        if (!tokensByLine.has(t.line)) tokensByLine.set(t.line, []);
        tokensByLine.get(t.line).push(t);
      }
      for (const line of Array.from(errorLines).sort((a, b) => a - b)) {
        const lineTokens = tokensByLine.get(line) || [];
        const lineErrors = diagnostics.filter((d) => d.line === line);
        console.group(`\u274C \u0421\u0442\u0440\u043E\u043A\u0430 ${line}`);
        for (const err of lineErrors) {
          console.error(`\u21B3 ${err.code}: ${err.message}`);
        }
        console.log(`\u{1F441}\uFE0F \u0427\u0442\u043E \u0432\u0438\u0434\u0438\u0442 \u041B\u0435\u043A\u0441\u0435\u0440:`);
        if (lineTokens.length === 0) {
          console.warn(`   (\u041F\u0443\u0441\u0442\u043E: \u041B\u0435\u043A\u0441\u0435\u0440 \u043F\u0440\u043E\u0438\u0433\u043D\u043E\u0440\u0438\u0440\u043E\u0432\u0430\u043B \u0441\u0442\u0440\u043E\u043A\u0443)`);
        } else {
          for (const t of lineTokens) {
            console.log(`   [\u041E\u0442\u0441\u0442\u0443\u043F: ${t.indentLevel}] "${t.value}"`);
          }
        }
        console.groupEnd();
      }
      console.groupEnd();
    }
    return diagnostics;
  }
  collectErrorNodes(nodes, diagnostics) {
    for (const node of nodes) {
      if (node.type === "Error" /* Error */) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_SYNTAX",
          message: node.message,
          line: node.line,
          col: node.col,
          source: "parser"
        });
      }
      if (node.children) this.collectErrorNodes(node.children, diagnostics);
    }
  }
  checkExpressions(nodes, exprParser, typeChecker, diagnostics) {
    for (const node of nodes) {
      if (node.type === "Guard" /* Guard */) {
        const guardNode = node;
        this.validateExpression(guardNode.condition, guardNode.line, guardNode.col, exprParser, typeChecker, diagnostics);
      }
      if (node.type === "If" /* If */ || node.type === "ElseIf" /* ElseIf */) {
        const branchNode = node;
        let conditionText = branchNode.condition;
        let conditionLine = branchNode.line;
        let conditionCol = branchNode.col;
        if (!conditionText && branchNode.children && branchNode.children.length > 0) {
          const firstChild = branchNode.children[0];
          if (firstChild.type === "Text" /* Text */) {
            conditionText = firstChild.value;
            conditionLine = firstChild.line;
            conditionCol = firstChild.col;
          }
        }
        if (conditionText) {
          this.validateExpression(conditionText, conditionLine, conditionCol, exprParser, typeChecker, diagnostics);
        } else {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_MISSING_CONDITION",
            message: `\u041A\u043E\u043D\u0441\u0442\u0440\u0443\u043A\u0446\u0438\u044F "${node.type === "If" /* If */ ? "\u0415\u0441\u043B\u0438" : "\u0418\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438"}" \u043D\u0435 \u0438\u043C\u0435\u0435\u0442 \u0443\u0441\u043B\u043E\u0432\u0438\u044F`,
            line: branchNode.line,
            col: branchNode.col,
            source: "linter"
          });
        }
      }
      if (node.type === "ChoiceOption" /* ChoiceOption */) {
        const option = node;
        if (option.condition) {
          this.validateExpression(option.condition, option.line, option.col, exprParser, typeChecker, diagnostics);
        }
      }
      if (node.children) this.checkExpressions(node.children, exprParser, typeChecker, diagnostics);
    }
  }
  validateExpression(condition, line, col, exprParser, typeChecker, diagnostics) {
    try {
      const exprAST = exprParser.parse(condition);
      const typeErrors = typeChecker.check(exprAST);
      for (const err of typeErrors) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_TYPE_MISMATCH",
          message: err,
          line,
          col,
          source: "type-checker"
        });
      }
    } catch (error) {
      diagnostics.push({
        severity: "error" /* Error */,
        code: "E_EXPR_SYNTAX",
        message: `\u041E\u0448\u0438\u0431\u043A\u0430 \u0432 \u0432\u044B\u0440\u0430\u0436\u0435\u043D\u0438\u0438: ${error}`,
        line,
        col,
        source: "expression-parser"
      });
    }
  }
  checkSemantics(nodes, registries, diagnostics) {
    for (const node of nodes) {
      if (node.type === "Command" /* Command */) {
        const cmdNode = node;
        const cmdDef = this.registryManager.getCommand(cmdNode.name);
        if (!cmdDef) {
          if (!this.registryManager.hasCharacter(cmdNode.name)) {
            diagnostics.push({
              severity: "error" /* Error */,
              code: "E_UNKNOWN_COMMAND",
              message: `\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u0438\u043B\u0438 \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436 "${cmdNode.name}"`,
              line: cmdNode.line,
              col: cmdNode.col,
              source: "linter"
            });
          }
        } else {
          this.validateCommandSignature(cmdNode, cmdDef, diagnostics);
        }
      }
      if (node.type === "Assignment" /* Assignment */) {
        const rawVarName = node.variable;
        const varDef = this.registryManager.getVariable(rawVarName);
        if (!varDef && !rawVarName.startsWith("temp.")) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_UNDECLARED_VARIABLE",
            message: `\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0430\u044F "${rawVarName}" \u043D\u0435 \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D\u0430 \u0432 config`,
            line: node.line,
            col: node.col,
            source: "linter"
          });
        }
      }
      if (node.children) this.checkSemantics(node.children, registries, diagnostics);
    }
  }
  /**
   * Проверяет соответствие аргументов команды её сигнатуре из конфига
   */
  validateCommandSignature(cmdNode, cmdDef, diagnostics) {
    const declaredArgs = cmdDef.args || [];
    const actualArgs = cmdNode.children || [];
    console.groupCollapsed(`\u{1F50D} [VN-DSL] \u0412\u0430\u043B\u0438\u0434\u0430\u0446\u0438\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u044B "${cmdNode.name}"`);
    console.log("Declared args:", declaredArgs);
    console.log("Actual args count:", actualArgs.length);
    console.log("Has variadic:", declaredArgs.some((a) => a.variadic));
    console.groupEnd();
    const requiredArgs = declaredArgs.filter((a) => !a.optional && !a.variadic);
    const hasVariadic = declaredArgs.some((a) => a.variadic);
    if (actualArgs.length < requiredArgs.length) {
      diagnostics.push({
        severity: "error" /* Error */,
        code: "E_TOO_FEW_ARGS",
        message: `\u041A\u043E\u043C\u0430\u043D\u0434\u0435 "${cmdNode.name}" \u043D\u0443\u0436\u043D\u043E \u043C\u0438\u043D\u0438\u043C\u0443\u043C ${requiredArgs.length} \u0430\u0440\u0433\u0443\u043C\u0435\u043D\u0442\u043E\u0432, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${actualArgs.length}`,
        line: cmdNode.line,
        col: cmdNode.col,
        source: "linter"
      });
      return;
    }
    if (!hasVariadic && actualArgs.length > declaredArgs.length) {
      diagnostics.push({
        severity: "error" /* Error */,
        code: "E_TOO_MANY_ARGS",
        message: `\u041A\u043E\u043C\u0430\u043D\u0434\u0435 "${cmdNode.name}" \u043D\u0443\u0436\u043D\u043E \u043C\u0430\u043A\u0441\u0438\u043C\u0443\u043C ${declaredArgs.length} \u0430\u0440\u0433\u0443\u043C\u0435\u043D\u0442\u043E\u0432, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E ${actualArgs.length}`,
        line: cmdNode.line,
        col: cmdNode.col,
        source: "linter"
      });
      return;
    }
    for (let i = 0; i < actualArgs.length; i++) {
      const arg = actualArgs[i];
      let decl = declaredArgs[i];
      if (i >= declaredArgs.length) {
        const lastDeclared = declaredArgs[declaredArgs.length - 1];
        if (lastDeclared && lastDeclared.variadic) {
          decl = lastDeclared;
        } else {
          continue;
        }
      }
      if (arg.type === "Text" /* Text */ && decl) {
        const value = arg.value;
        this.validateArgumentType(cmdNode.name, decl, value, arg.line, arg.col, diagnostics);
      }
    }
  }
  /**
   * Проверяет, соответствует ли значение аргумента ожидаемому типу
   */
  validateArgumentType(cmdName, decl, value, line, col, diagnostics) {
    const type = decl.type;
    if (type === "character") {
      const firstWord = value.split(/\s+/)[0];
      if (!this.registryManager.hasCharacter(firstWord)) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_INVALID_ARG_TYPE",
          message: `\u0410\u0440\u0433\u0443\u043C\u0435\u043D\u0442 "${decl.name}" \u043A\u043E\u043C\u0430\u043D\u0434\u044B "${cmdName}" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u0442\u0438\u043F character, \u043D\u043E "${firstWord}" \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D`,
          line,
          col,
          source: "linter"
        });
      }
    }
    if (type === "variable") {
      if (!this.registryManager.getVariable(value) && !value.startsWith("temp.")) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_INVALID_ARG_TYPE",
          message: `\u0410\u0440\u0433\u0443\u043C\u0435\u043D\u0442 "${decl.name}" \u043A\u043E\u043C\u0430\u043D\u0434\u044B "${cmdName}" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u0442\u0438\u043F variable, \u043D\u043E "${value}" \u043D\u0435 \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D\u0430`,
          line,
          col,
          source: "linter"
        });
      }
    }
    if (type === "number") {
      if (isNaN(Number(value))) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_INVALID_ARG_TYPE",
          message: `\u0410\u0440\u0433\u0443\u043C\u0435\u043D\u0442 "${decl.name}" \u043A\u043E\u043C\u0430\u043D\u0434\u044B "${cmdName}" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u0442\u0438\u043F number, \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E "${value}"`,
          line,
          col,
          source: "linter"
        });
      }
    }
    if (type === "bool") {
      const lower = value.toLowerCase();
      if (!["true", "false", "1", "0"].includes(lower)) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_INVALID_ARG_TYPE",
          message: `\u0410\u0440\u0433\u0443\u043C\u0435\u043D\u0442 "${decl.name}" \u043A\u043E\u043C\u0430\u043D\u0434\u044B "${cmdName}" \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u0442\u0438\u043F bool (true/false), \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u043E "${value}"`,
          line,
          col,
          source: "linter"
        });
      }
    }
  }
  /**
   * Проверяет корректность цепочки Если → Иначе если → Иначе (Рекурсивно)
   */
  checkIfChain(nodes, diagnostics) {
    let chainActive = false;
    let hasElse = false;
    for (const node of nodes) {
      if (node.type === "If" /* If */) {
        chainActive = true;
        hasElse = false;
      } else if (node.type === "ElseIf" /* ElseIf */) {
        if (!chainActive) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_ELSEIF_WITHOUT_IF",
            message: `"\u0418\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438" \u0431\u0435\u0437 \u043F\u0440\u0435\u0434\u0448\u0435\u0441\u0442\u0432\u0443\u044E\u0449\u0435\u0433\u043E "\u0415\u0441\u043B\u0438"`,
            line: node.line,
            col: node.col,
            source: "linter"
          });
        } else if (hasElse) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_ELSEIF_AFTER_ELSE",
            message: `"\u0418\u043D\u0430\u0447\u0435 \u0435\u0441\u043B\u0438" \u043D\u0435 \u043C\u043E\u0436\u0435\u0442 \u0438\u0434\u0442\u0438 \u043F\u043E\u0441\u043B\u0435 "\u0418\u043D\u0430\u0447\u0435"`,
            line: node.line,
            col: node.col,
            source: "linter"
          });
        }
      } else if (node.type === "Else" /* Else */) {
        if (!chainActive) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_ELSE_WITHOUT_IF",
            message: `"\u0418\u043D\u0430\u0447\u0435" \u0431\u0435\u0437 \u043F\u0440\u0435\u0434\u0448\u0435\u0441\u0442\u0432\u0443\u044E\u0449\u0435\u0433\u043E "\u0415\u0441\u043B\u0438"`,
            line: node.line,
            col: node.col,
            source: "linter"
          });
        } else if (hasElse) {
          diagnostics.push({
            severity: "error" /* Error */,
            code: "E_MULTIPLE_ELSE",
            message: `\u041D\u0435 \u043C\u043E\u0436\u0435\u0442 \u0431\u044B\u0442\u044C \u0434\u0432\u0443\u0445 "\u0418\u043D\u0430\u0447\u0435" \u0432 \u043E\u0434\u043D\u043E\u0439 \u0446\u0435\u043F\u043E\u0447\u043A\u0435`,
            line: node.line,
            col: node.col,
            source: "linter"
          });
        }
        hasElse = true;
      } else {
        chainActive = false;
        hasElse = false;
      }
      if (node.children && node.children.length > 0) {
        this.checkIfChain(node.children, diagnostics);
      }
    }
  }
  /**
   * Проверяет интерполяцию переменных {Имя.Переменной} в текстовых аргументах
   */
  checkInterpolation(nodes, diagnostics) {
    for (const node of nodes) {
      if (node.type === "Text" /* Text */) {
        const textNode = node;
        this.validateInterpolationInText(textNode.value, textNode.line, textNode.col, diagnostics);
      }
      if (node.type === "Dialog" /* Dialog */) {
        const dialogNode = node;
        if (dialogNode.text) {
          this.validateInterpolationInText(dialogNode.text, dialogNode.line, dialogNode.col, diagnostics);
        }
      }
      if (node.children) this.checkInterpolation(node.children, diagnostics);
    }
  }
  /**
   * Находит все {переменные} в тексте и проверяет их существование
   */
  validateInterpolationInText(text, line, col, diagnostics) {
    const regex = /\{([^}]+)\}/g;
    let match;
    while ((match = regex.exec(text)) !== null) {
      const varName = match[1].trim();
      if (varName.startsWith("temp.")) continue;
      if (!this.registryManager.getVariable(varName)) {
        diagnostics.push({
          severity: "error" /* Error */,
          code: "E_UNDECLARED_VARIABLE",
          message: `\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0430\u044F "${varName}" \u0432 \u0438\u043D\u0442\u0435\u0440\u043F\u043E\u043B\u044F\u0446\u0438\u0438 \u043D\u0435 \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D\u0430 \u0432 config`,
          line,
          col,
          source: "linter"
        });
      }
    }
  }
};

// src/cm6/decorations.ts
var import_view = require("@codemirror/view");
var import_state = require("@codemirror/state");
var forceUpdateEffect = import_state.StateEffect.define();
function createVNDslExtension(registryManager, linker, app) {
  return import_view.ViewPlugin.fromClass(
    class {
      constructor(view) {
        this.debounceTimer = null;
        this.decorations = import_view.Decoration.none;
        this.linter = new Linter(registryManager, linker);
        this.scheduleLint(view);
      }
      update(update) {
        if (update.docChanged) {
          this.decorations = this.decorations.map(update.changes);
        }
        const hasForceUpdate = update.transactions.some(
          (tr) => tr.effects.some((e) => e.is(forceUpdateEffect))
        );
        if (update.docChanged || hasForceUpdate) {
          this.scheduleLint(update.view);
        }
      }
      scheduleLint(view) {
        if (this.debounceTimer !== null) {
          window.clearTimeout(this.debounceTimer);
        }
        this.debounceTimer = window.setTimeout(() => {
          this.lint(view);
        }, 500);
      }
      lint(view) {
        var _a;
        const activeFile = app.workspace.getActiveFile();
        if (!activeFile || activeFile.extension !== "md") {
          this.decorations = import_view.Decoration.none;
          return;
        }
        if (activeFile.name.toLowerCase() === "config.md") {
          this.decorations = import_view.Decoration.none;
          return;
        }
        const cache = app.metadataCache.getFileCache(activeFile);
        const sceneId = (_a = cache == null ? void 0 : cache.frontmatter) == null ? void 0 : _a.scene_id;
        if (typeof sceneId !== "string" || sceneId.trim().length === 0) {
          this.decorations = import_view.Decoration.none;
          return;
        }
        const doc = view.state.doc;
        const source = doc.toString();
        const diagnostics = this.linter.lint(source, sceneId);
        const decorationItems = [];
        for (const diag of diagnostics) {
          try {
            const line = doc.line(diag.line);
            const from = line.from + Math.max(0, diag.col - 1);
            const to = line.to;
            const isError = diag.severity === "error" /* Error */;
            decorationItems.push({
              from,
              to,
              decoration: import_view.Decoration.mark({
                class: isError ? "cm-vn-error" : "cm-vn-warning",
                attributes: {
                  title: `[${diag.code}] ${diag.message}`
                }
              })
            });
          } catch (e) {
          }
        }
        const linesCount = doc.lines;
        for (let i = 1; i <= linesCount; i++) {
          try {
            const line = doc.line(i);
            const text = line.text;
            const trimmed = text.trim();
            if (!trimmed) continue;
            const lineStartPos = line.from;
            const spaces = text.length - text.trimStart().length;
            const occupiedIntervals = [];
            const registerDecoration = (localFrom, localTo, className) => {
              if (localFrom >= localTo) return;
              const hasOverlap = occupiedIntervals.some(
                (r) => localFrom >= r.from && localFrom < r.to || localTo > r.from && localTo <= r.to || localFrom <= r.from && localTo >= r.to
              );
              if (!hasOverlap) {
                decorationItems.push({
                  from: lineStartPos + localFrom,
                  to: lineStartPos + localTo,
                  decoration: import_view.Decoration.mark({ class: className })
                });
                occupiedIntervals.push({ from: localFrom, to: localTo });
              }
            };
            const highlightVariablesAndOperators = (sourceText, offset) => {
              const varRegex = /([a-zA-Zа-яА-Я_][a-zA-Zа-яА-Я0-9_]*\s*[\.:]\s*[a-zA-Zа-яА-Я0-9_]+)/g;
              let varMatch;
              while ((varMatch = varRegex.exec(sourceText)) !== null) {
                const fullVarName = varMatch[1];
                if (registryManager.getVariable(fullVarName) || fullVarName.trim().startsWith("temp.")) {
                  registerDecoration(
                    offset + varMatch.index,
                    offset + varMatch.index + fullVarName.length,
                    "cm-vn-variable"
                  );
                }
              }
              const opRegex = /==|!=|>=|<=|&&|\|\||\+|-|\*|\/|>|<|=/g;
              let opMatch;
              while ((opMatch = opRegex.exec(sourceText)) !== null) {
                registerDecoration(
                  offset + opMatch.index,
                  offset + opMatch.index + opMatch[0].length,
                  "cm-vn-operator"
                );
              }
            };
            const commentRegex = /%%.*?%%/g;
            let commentMatch;
            while ((commentMatch = commentRegex.exec(text)) !== null) {
              occupiedIntervals.push({
                from: commentMatch.index,
                to: commentMatch.index + commentMatch[0].length
              });
            }
            const linkRegex = /!?\[\[.*?\]\]/g;
            let linkMatch;
            while ((linkMatch = linkRegex.exec(text)) !== null) {
              registerDecoration(
                linkMatch.index,
                linkMatch.index + linkMatch[0].length,
                "cm-vn-transition"
              );
            }
            const condMatch = trimmed.match(/^(если|иначе если|иначе_если|иначе|else\s+if|else|elif|выбор)\b/i);
            if (condMatch) {
              const cmdWord = condMatch[1];
              const cmdStart = spaces;
              const cmdEnd = cmdStart + cmdWord.length;
              registerDecoration(cmdStart, cmdEnd, "cm-vn-command");
              highlightVariablesAndOperators(text, 0);
              continue;
            }
            if (trimmed.startsWith("(") && trimmed.endsWith(")")) {
              registerDecoration(spaces, spaces + 1, "cm-vn-operator");
              registerDecoration(text.length - 1, text.length, "cm-vn-operator");
              highlightVariablesAndOperators(text, 0);
              continue;
            }
            const assignOpRegex = /(?<![><!=])=(?![=])|\+=|-=|\*=|\/=|\+\+|--/;
            const assignOpMatch = text.match(assignOpRegex);
            if (assignOpMatch && assignOpMatch.index !== void 0) {
              const varStart = spaces;
              const varEnd = assignOpMatch.index;
              registerDecoration(varStart, varEnd, "cm-vn-variable");
              const opStart = assignOpMatch.index;
              const opEnd = opStart + assignOpMatch[0].length;
              registerDecoration(opStart, opEnd, "cm-vn-operator");
              const rightStart = assignOpMatch.index + assignOpMatch[0].length;
              const rightPart = text.substring(rightStart);
              highlightVariablesAndOperators(rightPart, rightStart);
              continue;
            }
            const matchFirstWord = trimmed.match(/^([a-zA-Zа-яА-Я_][a-zA-Zа-яА-Я0-9_]*)/);
            if (matchFirstWord) {
              const firstWord = matchFirstWord[1];
              const wordStart = spaces;
              const wordEnd = wordStart + firstWord.length;
              if (registryManager.hasCharacter(firstWord)) {
                registerDecoration(wordStart, wordEnd, "cm-vn-character");
              } else if (registryManager.getCommand(firstWord)) {
                registerDecoration(wordStart, wordEnd, "cm-vn-command");
              }
            }
          } catch (e) {
          }
        }
        decorationItems.sort((a, b) => {
          if (a.from !== b.from) return a.from - b.from;
          return b.to - a.to;
        });
        const builder = new import_state.RangeSetBuilder();
        for (const item of decorationItems) {
          try {
            builder.add(item.from, item.to, item.decoration);
          } catch (e) {
          }
        }
        this.decorations = builder.finish();
      }
      destroy() {
        if (this.debounceTimer !== null) {
          window.clearTimeout(this.debounceTimer);
        }
      }
    },
    {
      decorations: (v) => v.decorations
    }
  );
}

// src/exporter/exporter.ts
var Exporter = class {
  constructor(linker, registry, fileToSceneId = /* @__PURE__ */ new Map()) {
    this.linker = linker;
    this.registry = registry;
    this.fileToSceneId = fileToSceneId;
  }
  exportScene(ast, metadata) {
    const sceneId = metadata.scene_id || ast.sceneId;
    const nodes = [];
    const anchors = {};
    this.flattenNodes(ast.children, nodes, anchors, sceneId);
    return {
      scene_id: sceneId,
      metadata: {
        title: metadata.title,
        tags: metadata.tags,
        author: metadata.author
      },
      anchors,
      nodes
    };
  }
  /**
   * УМНЫЙ АДАПТЕР: Группирует плоские ноды парсера в полноценные диалоги
   */
  normalizeChildren(nodes) {
    var _a, _b;
    const normalized = [];
    let i = 0;
    while (i < nodes.length) {
      const current = nodes[i];
      if (current.type === "Text" /* Text */ && this.registry.hasCharacter(current.value.trim())) {
        const charName = current.value.trim();
        const dialogNode = {
          type: "Dialog" /* Dialog */,
          character: charName,
          text: "",
          line: current.line,
          col: current.col,
          indentLevel: current.indentLevel,
          children: []
        };
        i++;
        while (i < nodes.length) {
          const nextNode = nodes[i];
          if (nextNode.type === "Text" /* Text */ && this.registry.hasCharacter(nextNode.value.trim())) {
            break;
          }
          if (nextNode.type === "Text" /* Text */) {
            (_a = dialogNode.children) == null ? void 0 : _a.push(nextNode);
          } else if (nextNode.type === "ChoiceOption" /* ChoiceOption */) {
            const opt = nextNode;
            (_b = dialogNode.children) == null ? void 0 : _b.push({
              type: "Text" /* Text */,
              value: `*${opt.text}`,
              line: nextNode.line,
              col: nextNode.col,
              indentLevel: nextNode.indentLevel
            });
          } else {
            break;
          }
          i++;
        }
        dialogNode.text = this.collectTextFromChildren(dialogNode.children || []);
        normalized.push(dialogNode);
      } else {
        normalized.push(current);
        i++;
      }
    }
    return normalized;
  }
  flattenNodes(nodes, output, anchors, sceneId) {
    let pendingAnchor;
    const normalizedNodes = this.normalizeChildren(nodes);
    for (const node of normalizedNodes) {
      if (node.type === "Anchor" /* Anchor */) {
        pendingAnchor = `^${node.name}`;
        continue;
      }
      const exported = this.convertNode(node, sceneId, output, anchors);
      if (!exported) continue;
      if (Array.isArray(exported)) {
        for (let i = 0; i < exported.length; i++) {
          const index = output.length;
          output.push(exported[i]);
          if (i === 0 && pendingAnchor) {
            anchors[pendingAnchor] = index;
            exported[i].anchor = pendingAnchor;
            pendingAnchor = void 0;
          }
        }
      } else {
        const index = output.length;
        output.push(exported);
        if (pendingAnchor) {
          anchors[pendingAnchor] = index;
          exported.anchor = pendingAnchor;
          pendingAnchor = void 0;
        }
      }
    }
  }
  convertNode(node, sceneId, output, anchors) {
    switch (node.type) {
      case "Dialog" /* Dialog */:
        return this.convertDialog(node);
      case "Command" /* Command */:
        return this.convertCommand(node, sceneId);
      case "Assignment" /* Assignment */:
        return this.convertAssignment(node);
      case "Jump" /* Jump */:
        return this.convertJump(node, sceneId);
      case "Call" /* Call */:
        return this.convertCall(node, sceneId);
      case "Choice" /* Choice */:
        return this.convertChoice(node, sceneId);
      case "Guard" /* Guard */:
        return this.convertGuard(node, sceneId, output, anchors);
      case "If" /* If */:
        return this.convertIf(node, sceneId, output, anchors);
      case "ElseIf" /* ElseIf */:
        return this.convertIf(node, sceneId, output, anchors);
      case "Else" /* Else */:
        return this.convertElse(node, sceneId, output, anchors);
      default:
        return null;
    }
  }
  convertDialog(node) {
    return {
      type: "Dialog",
      character: node.character,
      text: node.text || this.collectTextFromChildren(node.children || [])
    };
  }
  convertCommand(node, sceneId) {
    if (node.name === "\u0412\u044B\u0431\u043E\u0440") {
      const options = [];
      const children = node.children || [];
      for (const child of children) {
        if (child.type === "Text" /* Text */) {
          const val = child.value;
          const match = val.match(/^!?\[\[([^|\]]+)(?:\|([^\]]+))?\]\]/);
          if (match) {
            const rawTarget = match[1].trim();
            const text = match[2] ? match[2].trim() : rawTarget;
            const { targetScene, targetAnchor } = this.parseTarget(rawTarget, sceneId);
            options.push({
              text,
              condition: void 0,
              target_scene: targetScene,
              target_anchor: targetAnchor
            });
          }
        } else if (child.type === "ChoiceOption" /* ChoiceOption */) {
          const choiceOpt = child;
          const { targetScene, targetAnchor } = this.parseTarget(choiceOpt.target, sceneId);
          options.push({
            text: choiceOpt.text,
            condition: choiceOpt.condition,
            target_scene: targetScene,
            target_anchor: targetAnchor
          });
        }
      }
      return {
        type: "Choice",
        options
      };
    }
    return {
      type: "Command",
      name: node.name,
      args: (node.children || []).filter((c) => c.type === "Text" /* Text */).map((c) => c.value)
    };
  }
  convertAssignment(node) {
    return {
      type: "Assignment",
      variable: node.variable,
      operator: node.operator,
      value: node.value
    };
  }
  convertJump(node, currentSceneId) {
    const { targetScene, targetAnchor } = this.parseTarget(node.target, currentSceneId);
    return {
      type: "Jump",
      target_scene: targetScene,
      target_anchor: targetAnchor,
      display_text: node.displayText
    };
  }
  convertCall(node, currentSceneId) {
    const { targetScene, targetAnchor } = this.parseTarget(node.target, currentSceneId);
    return {
      type: "Call",
      target_scene: targetScene,
      target_anchor: targetAnchor,
      display_text: node.displayText
    };
  }
  convertChoice(node, currentSceneId) {
    const options = (node.children || []).filter((c) => c.type === "ChoiceOption" /* ChoiceOption */).map((opt) => {
      const choiceOpt = opt;
      const { targetScene, targetAnchor } = this.parseTarget(choiceOpt.target, currentSceneId);
      return {
        text: choiceOpt.text,
        condition: choiceOpt.condition,
        target_scene: targetScene,
        target_anchor: targetAnchor
      };
    });
    return {
      type: "Choice",
      options
    };
  }
  convertGuard(node, currentSceneId, output, anchors) {
    const guardNode = {
      type: "Guard",
      condition: node.condition
    };
    const result = [guardNode];
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId);
      for (const compiledNode of tempOutput) {
        result.push(compiledNode);
      }
    }
    return result;
  }
  convertIf(node, currentSceneId, output, anchors) {
    const thenBranchIndices = [];
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId);
      for (const compiledNode of tempOutput) {
        const index = output.length;
        output.push(compiledNode);
        thenBranchIndices.push(index);
      }
    }
    return {
      type: "If",
      condition: node.condition || this.extractConditionFromChildren(node),
      then_branch: thenBranchIndices
    };
  }
  convertElse(node, currentSceneId, output, anchors) {
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId);
      for (const compiledNode of tempOutput) {
        output.push(compiledNode);
      }
    }
    return null;
  }
  extractConditionFromChildren(node) {
    if (node.children && node.children.length > 0) {
      const firstChild = node.children[0];
      if (firstChild.type === "Text" /* Text */) {
        return firstChild.value;
      }
    }
    return "true";
  }
  collectTextFromChildren(children) {
    return children.map((c) => {
      if (c.type === "Text" /* Text */) {
        return c.value;
      }
      if (c.type === "ChoiceOption" /* ChoiceOption */) {
        const opt = c;
        return opt.text || opt.target || "";
      }
      return "";
    }).filter((t) => t.length > 0).join("\n");
  }
  parseTarget(target, currentSceneId) {
    if (target.startsWith("^")) {
      return { targetScene: currentSceneId, targetAnchor: target };
    }
    if (target.includes("^")) {
      const [scene, anchor] = target.split("^");
      const resolvedScene2 = this.fileToSceneId.get(scene) || scene;
      return { targetScene: resolvedScene2, targetAnchor: `^${anchor}` };
    }
    const resolvedScene = this.fileToSceneId.get(target) || target;
    return { targetScene: resolvedScene };
  }
  extractSceneLinks(ast) {
    const links = /* @__PURE__ */ new Set();
    const normalized = this.normalizeChildren(ast.children);
    this.collectLinks(normalized, links, ast.sceneId);
    return Array.from(links);
  }
  collectLinks(nodes, links, sceneId) {
    for (const node of nodes) {
      if (node.type === "Jump" /* Jump */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "Call" /* Call */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "ChoiceOption" /* ChoiceOption */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "Command" /* Command */ && node.name === "\u0412\u044B\u0431\u043E\u0440") {
        const children = node.children || [];
        for (const child of children) {
          if (child.type === "Text" /* Text */) {
            const val = child.value;
            const match = val.match(/^!?\[\[([^|\]]+)/);
            if (match) {
              const scenePart = match[1].split("^")[0].trim();
              if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
            }
          }
        }
      }
      if (node.children && node.type !== "Dialog" /* Dialog */ && node.type !== "Command" /* Command */) {
        const normalizedChildren = this.normalizeChildren(node.children);
        this.collectLinks(normalizedChildren, links, sceneId);
      }
    }
  }
};

// src/exporter/rds-exporter.ts
var RDSExporter = class {
  constructor(linker, registry, fileToSceneId = /* @__PURE__ */ new Map()) {
    this.linker = linker;
    this.registry = registry;
    this.fileToSceneId = fileToSceneId;
  }
  exportScene(ast, metadata) {
    const sceneId = metadata.scene_id || ast.sceneId;
    const nodes = [];
    const anchors = {};
    const defaultMode = metadata.mode || "novel";
    this.flattenNodes(ast.children, nodes, anchors, sceneId, defaultMode);
    return {
      scene_id: sceneId,
      metadata: {
        title: metadata.title,
        tags: metadata.tags,
        author: metadata.author,
        mode: defaultMode
      },
      anchors,
      nodes
    };
  }
  /**
   * УМНЫЙ АДАПТЕР: Группирует плоские ноды парсера в полноценные диалоги
   */
  normalizeChildren(nodes) {
    var _a, _b;
    const normalized = [];
    let i = 0;
    while (i < nodes.length) {
      const current = nodes[i];
      if (current.type === "Text" /* Text */ && this.registry.hasCharacter(current.value.trim())) {
        const charName = current.value.trim();
        const dialogNode = {
          type: "Dialog" /* Dialog */,
          character: charName,
          text: "",
          line: current.line,
          col: current.col,
          indentLevel: current.indentLevel,
          children: []
        };
        i++;
        while (i < nodes.length) {
          const nextNode = nodes[i];
          if (nextNode.type === "Text" /* Text */ && this.registry.hasCharacter(nextNode.value.trim())) {
            break;
          }
          if (nextNode.type === "Text" /* Text */) {
            (_a = dialogNode.children) == null ? void 0 : _a.push(nextNode);
          } else if (nextNode.type === "ChoiceOption" /* ChoiceOption */) {
            const opt = nextNode;
            (_b = dialogNode.children) == null ? void 0 : _b.push({
              type: "Text" /* Text */,
              value: `*${opt.text}`,
              line: nextNode.line,
              col: nextNode.col,
              indentLevel: nextNode.indentLevel
            });
          } else {
            break;
          }
          i++;
        }
        dialogNode.text = this.getDialogText(dialogNode);
        normalized.push(dialogNode);
      } else {
        normalized.push(current);
        i++;
      }
    }
    return normalized;
  }
  flattenNodes(nodes, output, anchors, sceneId, mode) {
    let pendingAnchor;
    const normalizedNodes = this.normalizeChildren(nodes);
    for (const node of normalizedNodes) {
      if (node.type === "Anchor" /* Anchor */) {
        pendingAnchor = `^${node.name}`;
        continue;
      }
      const exported = this.convertNode(node, sceneId, output, anchors, mode);
      if (!exported) continue;
      if (Array.isArray(exported)) {
        for (let i = 0; i < exported.length; i++) {
          const index = output.length;
          output.push(exported[i]);
          if (i === 0 && pendingAnchor) {
            anchors[pendingAnchor] = index;
            exported[i].anchor = pendingAnchor;
            pendingAnchor = void 0;
          }
        }
      } else {
        const index = output.length;
        output.push(exported);
        if (pendingAnchor) {
          anchors[pendingAnchor] = index;
          exported.anchor = pendingAnchor;
          pendingAnchor = void 0;
        }
      }
    }
  }
  convertNode(node, sceneId, output, anchors, mode) {
    switch (node.type) {
      case "Dialog" /* Dialog */:
        const dialogNode = node;
        const text = this.getDialogText(dialogNode).trim();
        if (text.length === 0) {
          return null;
        }
        return this.convertDialog(dialogNode, mode);
      case "Command" /* Command */:
        return this.convertCommand(node, sceneId);
      case "Assignment" /* Assignment */:
        return this.convertAssignment(node);
      case "Jump" /* Jump */:
        return this.convertJump(node, sceneId);
      case "Call" /* Call */:
        return this.convertCall(node, sceneId);
      case "Choice" /* Choice */:
        return this.convertChoice(node, sceneId);
      case "Guard" /* Guard */:
        return this.convertGuard(node, sceneId, anchors);
      case "If" /* If */:
        return this.convertIf(node, sceneId, output, anchors);
      case "ElseIf" /* ElseIf */:
        return this.convertIf(node, sceneId, output, anchors);
      case "Else" /* Else */:
        return this.convertElse(node, sceneId, output, anchors);
      default:
        return null;
    }
  }
  getDialogText(node) {
    if (node.text && node.text.trim().length > 0) {
      return node.text;
    }
    if (!node.children || node.children.length === 0) {
      return "";
    }
    return node.children.map((c) => {
      if (c.type === "Text" /* Text */) {
        return c.value;
      }
      if (c.type === "ChoiceOption" /* ChoiceOption */) {
        const opt = c;
        return opt.text || opt.target || "";
      }
      return "";
    }).filter((t) => t.length > 0).join("\n");
  }
  convertDialog(node, mode) {
    const isMessenger = mode.toLowerCase() === "messenger" || mode.toLowerCase() === "mobile";
    const text = this.getDialogText(node);
    if (isMessenger) {
      return {
        type: "SpeechMessageNode",
        character: node.character,
        text,
        selected_avatar_name: "Default"
      };
    } else {
      return {
        type: "SpeechNovellNode",
        character: node.character,
        text,
        focus_on_speaker: true
      };
    }
  }
  convertAssignment(node) {
    const rawVarName = node.variable;
    const varDef = this.registry.getVariable(rawVarName);
    const canonicalVarName = varDef ? varDef.name : rawVarName;
    const parts = canonicalVarName.split(".");
    const isCharacterVar = varDef && this.registry.hasCharacter(parts[0]);
    const characterName = isCharacterVar ? parts[0] : void 0;
    const varNameOnly = isCharacterVar ? parts[1] : canonicalVarName;
    let op = "Set";
    if (node.operator === "+=") op = "Add";
    if (node.operator === "-=") op = "Subtract";
    if (node.operator === "*=") op = "Multiply";
    if (node.operator === "/=") op = "Divide";
    if (node.operator === "++") op = "Increment";
    if (node.operator === "--") op = "Decrement";
    if (isCharacterVar && varDef) {
      let varType = varDef.type;
      if (varType === "var") {
        if (node.value === "true" || node.value === "false") {
          varType = "bool";
        } else if (!isNaN(Number(node.value))) {
          varType = "int";
        } else {
          varType = "string";
        }
      }
      let nodeType = "CharacterModifyIntNode";
      if (varType === "float") nodeType = "CharacterModifyFloatNode";
      if (varType === "bool") {
        nodeType = "CharacterModifyBoolNode";
        op = node.value === "false" ? "SetFalse" : "SetTrue";
      }
      if (varType === "string") nodeType = "CharacterModifyStringNode";
      return {
        type: nodeType,
        character: characterName,
        variable: varNameOnly,
        operator: op,
        value: node.value
      };
    } else {
      return {
        type: "ModifyIntNode",
        variable: canonicalVarName,
        operator: op,
        value: node.value
      };
    }
  }
  convertIf(node, currentSceneId, output, anchors) {
    const thenBranchIndices = [];
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId, "novel");
      for (const compiledNode of tempOutput) {
        const index = output.length;
        output.push(compiledNode);
        thenBranchIndices.push(index);
      }
    }
    const conditionStr = node.condition || "true";
    const condInfo = this.parseConditionString(conditionStr);
    const varDef = this.registry.getVariable(condInfo.left);
    const parts = condInfo.left.split(".");
    const isCharacterVar = varDef && this.registry.hasCharacter(parts[0]);
    const characterName = isCharacterVar ? parts[0] : void 0;
    const varNameOnly = isCharacterVar ? parts[1] : condInfo.left;
    let nodeType = "IntConditionNode";
    if (isCharacterVar && varDef) {
      const varType = varDef.type;
      nodeType = "CharacterIntConditionNode";
      if (varType === "float") nodeType = "CharacterFloatConditionNode";
      if (varType === "bool") nodeType = "CharacterBoolConditionNode";
      if (varType === "string") nodeType = "CharacterStringConditionNode";
    } else if (varDef && varDef.type === "string") {
      nodeType = "StringConditionNode";
    }
    return {
      type: nodeType,
      ...characterName ? { character: characterName } : {},
      variable: varNameOnly,
      operator: condInfo.op,
      value: condInfo.right,
      then_branch: thenBranchIndices
    };
  }
  convertElse(node, currentSceneId, output, anchors) {
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId, "novel");
      for (const compiledNode of tempOutput) {
        output.push(compiledNode);
      }
    }
    return null;
  }
  convertJump(node, currentSceneId) {
    const { targetScene, targetAnchor } = this.parseTarget(node.target, currentSceneId);
    return {
      type: "EndNode",
      target_scene: targetScene,
      target_anchor: targetAnchor,
      display_text: node.displayText
    };
  }
  convertCall(node, currentSceneId) {
    const { targetScene, targetAnchor } = this.parseTarget(node.target, currentSceneId);
    return {
      type: "SubDialogueNode",
      target_scene: targetScene,
      target_anchor: targetAnchor,
      display_text: node.displayText
    };
  }
  convertChoice(node, currentSceneId) {
    const options = (node.children || []).filter((c) => c.type === "ChoiceOption" /* ChoiceOption */).map((opt) => {
      const choiceOpt = opt;
      const { targetScene, targetAnchor } = this.parseTarget(choiceOpt.target, currentSceneId);
      return {
        text: choiceOpt.text,
        condition: choiceOpt.condition,
        target_scene: targetScene,
        target_anchor: targetAnchor
      };
    });
    return {
      type: "OptionNodeText",
      options
    };
  }
  convertGuard(node, currentSceneId, anchors) {
    const guardNode = {
      type: "Guard",
      condition: node.condition
    };
    const result = [guardNode];
    if (node.children && node.children.length > 0) {
      const tempOutput = [];
      this.flattenNodes(node.children, tempOutput, anchors, currentSceneId, "novel");
      for (const compiledNode of tempOutput) {
        result.push(compiledNode);
      }
    }
    return result;
  }
  convertCommand(node, sceneId) {
    if (node.name === "\u0412\u044B\u0431\u043E\u0440") {
      const options = [];
      const children = node.children || [];
      for (const child of children) {
        if (child.type === "Text" /* Text */) {
          const val = child.value;
          const match = val.match(/^!?\[\[([^|\]]+)(?:\|([^\]]+))?\]\]/);
          if (match) {
            const rawTarget = match[1].trim();
            const text = match[2] ? match[2].trim() : rawTarget;
            const { targetScene, targetAnchor } = this.parseTarget(rawTarget, sceneId);
            options.push({
              text,
              condition: void 0,
              target_scene: targetScene,
              target_anchor: targetAnchor
            });
          }
        } else if (child.type === "ChoiceOption" /* ChoiceOption */) {
          const choiceOpt = child;
          const { targetScene, targetAnchor } = this.parseTarget(choiceOpt.target, sceneId);
          options.push({
            text: choiceOpt.text,
            condition: choiceOpt.condition,
            target_scene: targetScene,
            target_anchor: targetAnchor
          });
        }
      }
      return {
        type: "OptionNodeText",
        options
      };
    }
    const cmdMapping = {
      "\u0424\u043E\u043D": "SetBackgroundNode",
      "\u041E\u0447\u0438\u0441\u0442\u0438\u0442\u044C\u0424\u043E\u043D": "ClearBackgroundNode",
      "\u0421\u043F\u0440\u0430\u0439\u0442": "ShowSpriteInSlot",
      "\u0423\u0431\u0440\u0430\u0442\u044C\u0421\u043F\u0440\u0430\u0439\u0442": "RemoveSpriteFromSlot",
      "\u0414\u0432\u0438\u0433\u0430\u0442\u044C\u0421\u043F\u0440\u0430\u0439\u0442": "TranslateCharacterSpriteNode",
      "\u041E\u0432\u0435\u0440\u043B\u0435\u0439": "SetBgOverlayNode",
      "\u0428\u0430\u043F\u043A\u0430\u0427\u0430\u0442\u0430": "SetChatHeaderNode",
      "\u0422\u0435\u043B\u0435\u0444\u043E\u043D": "PhoneControlNode",
      "\u0421\u043E\u0431\u044B\u0442\u0438\u0435": "EventNode",
      "\u041B\u043E\u0433": "DebugLogNode",
      "\u041F\u0440\u0435\u0434\u0443\u043F\u0440\u0435\u0436\u0434\u0435\u043D\u0438\u0435": "DebugWarningNode",
      "\u041E\u0448\u0438\u0431\u043A\u0430": "DebugErrorNode",
      "\u0417\u0430\u043C\u0435\u0442\u043A\u0430": "NoteNode"
    };
    const targetType = cmdMapping[node.name] || "Command";
    if (targetType === "NoteNode") {
      return {
        type: "NoteNode",
        text: (node.children || []).map((c) => c.value).join("\n")
      };
    }
    return {
      type: targetType,
      name: node.name,
      args: (node.children || []).filter((c) => c.type === "Text" /* Text */).map((c) => c.value)
    };
  }
  parseConditionString(cond) {
    const match = cond.match(/(==|!=|>=|<=|>|<)/);
    if (!match) {
      return { left: cond.trim(), op: "Equal", right: "true" };
    }
    const opStr = match[1];
    let op = "Equal";
    if (opStr === "!=") op = "NotEqual";
    if (opStr === ">") op = "Greater";
    if (opStr === "<") op = "Less";
    if (opStr === ">=") op = "GreaterOrEqual";
    if (opStr === "<=") op = "LessOrEqual";
    const parts = cond.split(opStr);
    return {
      left: parts[0].trim(),
      op,
      right: parts[1].trim()
    };
  }
  parseTarget(target, currentSceneId) {
    if (target.startsWith("^")) {
      return { targetScene: currentSceneId, targetAnchor: target };
    }
    if (target.includes("^")) {
      const [scene, anchor] = target.split("^");
      const resolvedScene2 = this.fileToSceneId.get(scene) || scene;
      return { targetScene: resolvedScene2, targetAnchor: `^${anchor}` };
    }
    const resolvedScene = this.fileToSceneId.get(target) || target;
    return { targetScene: resolvedScene };
  }
  extractSceneLinks(ast) {
    const links = /* @__PURE__ */ new Set();
    const normalized = this.normalizeChildren(ast.children);
    this.collectLinks(normalized, links, ast.sceneId);
    return Array.from(links);
  }
  collectLinks(nodes, links, sceneId) {
    for (const node of nodes) {
      if (node.type === "Jump" /* Jump */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "Call" /* Call */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "ChoiceOption" /* ChoiceOption */) {
        const scenePart = node.target.split("^")[0];
        if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
      }
      if (node.type === "Command" /* Command */ && node.name === "\u0412\u044B\u0431\u043E\u0440") {
        const children = node.children || [];
        for (const child of children) {
          if (child.type === "Text" /* Text */) {
            const val = child.value;
            const match = val.match(/^!?\[\[([^|\]]+)/);
            if (match) {
              const scenePart = match[1].split("^")[0].trim();
              if (scenePart && !scenePart.startsWith("^")) links.add(scenePart);
            }
          }
        }
      }
      if (node.children && node.type !== "Dialog" /* Dialog */ && node.type !== "Command" /* Command */) {
        const normalizedChildren = this.normalizeChildren(node.children);
        this.collectLinks(normalizedChildren, links, sceneId);
      }
    }
  }
};

// node_modules/js-yaml/dist/js-yaml.mjs
var __create = Object.create;
var __defProp2 = Object.defineProperty;
var __getOwnPropDesc2 = Object.getOwnPropertyDescriptor;
var __getOwnPropNames2 = Object.getOwnPropertyNames;
var __getProtoOf = Object.getPrototypeOf;
var __hasOwnProp2 = Object.prototype.hasOwnProperty;
var __commonJSMin = (cb, mod) => () => (mod || (cb((mod = { exports: {} }).exports, mod), cb = null), mod.exports);
var __copyProps2 = (to, from, except, desc) => {
  if (from && typeof from === "object" || typeof from === "function") for (var keys = __getOwnPropNames2(from), i = 0, n = keys.length, key; i < n; i++) {
    key = keys[i];
    if (!__hasOwnProp2.call(to, key) && key !== except) __defProp2(to, key, {
      get: ((k) => from[k]).bind(null, key),
      enumerable: !(desc = __getOwnPropDesc2(from, key)) || desc.enumerable
    });
  }
  return to;
};
var __toESM = (mod, isNodeMode, target) => (target = mod != null ? __create(__getProtoOf(mod)) : {}, __copyProps2(isNodeMode || !mod || !mod.__esModule ? __defProp2(target, "default", {
  value: mod,
  enumerable: true
}) : target, mod));
var require_common = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  function isNothing(subject) {
    return typeof subject === "undefined" || subject === null;
  }
  function isObject(subject) {
    return typeof subject === "object" && subject !== null;
  }
  function toArray(sequence) {
    if (Array.isArray(sequence)) return sequence;
    else if (isNothing(sequence)) return [];
    return [sequence];
  }
  function extend(target, source) {
    if (source) {
      const sourceKeys = Object.keys(source);
      for (let index = 0, length = sourceKeys.length; index < length; index += 1) {
        const key = sourceKeys[index];
        target[key] = source[key];
      }
    }
    return target;
  }
  function repeat(string, count) {
    let result = "";
    for (let cycle = 0; cycle < count; cycle += 1) result += string;
    return result;
  }
  function isNegativeZero(number) {
    return number === 0 && Number.NEGATIVE_INFINITY === 1 / number;
  }
  module2.exports.isNothing = isNothing;
  module2.exports.isObject = isObject;
  module2.exports.toArray = toArray;
  module2.exports.repeat = repeat;
  module2.exports.isNegativeZero = isNegativeZero;
  module2.exports.extend = extend;
}));
var require_exception = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  function formatError(exception, compact) {
    let where = "";
    const message = exception.reason || "(unknown reason)";
    if (!exception.mark) return message;
    if (exception.mark.name) where += 'in "' + exception.mark.name + '" ';
    where += "(" + (exception.mark.line + 1) + ":" + (exception.mark.column + 1) + ")";
    if (!compact && exception.mark.snippet) where += "\n\n" + exception.mark.snippet;
    return message + " " + where;
  }
  function YAMLException2(reason, mark) {
    Error.call(this);
    this.name = "YAMLException";
    this.reason = reason;
    this.mark = mark;
    this.message = formatError(this, false);
    if (Error.captureStackTrace) Error.captureStackTrace(this, this.constructor);
    else this.stack = (/* @__PURE__ */ new Error()).stack || "";
  }
  YAMLException2.prototype = Object.create(Error.prototype);
  YAMLException2.prototype.constructor = YAMLException2;
  YAMLException2.prototype.toString = function toString(compact) {
    return this.name + ": " + formatError(this, compact);
  };
  module2.exports = YAMLException2;
}));
var require_snippet = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var common = require_common();
  function getLine(buffer, lineStart, lineEnd, position, maxLineLength) {
    let head = "";
    let tail = "";
    const maxHalfLength = Math.floor(maxLineLength / 2) - 1;
    if (position - lineStart > maxHalfLength) {
      head = " ... ";
      lineStart = position - maxHalfLength + head.length;
    }
    if (lineEnd - position > maxHalfLength) {
      tail = " ...";
      lineEnd = position + maxHalfLength - tail.length;
    }
    return {
      str: head + buffer.slice(lineStart, lineEnd).replace(/\t/g, "\u2192") + tail,
      pos: position - lineStart + head.length
    };
  }
  function padStart(string, max) {
    return common.repeat(" ", max - string.length) + string;
  }
  function makeSnippet(mark, options) {
    options = Object.create(options || null);
    if (!mark.buffer) return null;
    if (!options.maxLength) options.maxLength = 79;
    if (typeof options.indent !== "number") options.indent = 1;
    if (typeof options.linesBefore !== "number") options.linesBefore = 3;
    if (typeof options.linesAfter !== "number") options.linesAfter = 2;
    const re = /\r?\n|\r|\0/g;
    const lineStarts = [0];
    const lineEnds = [];
    let match;
    let foundLineNo = -1;
    while (match = re.exec(mark.buffer)) {
      lineEnds.push(match.index);
      lineStarts.push(match.index + match[0].length);
      if (mark.position <= match.index && foundLineNo < 0) foundLineNo = lineStarts.length - 2;
    }
    if (foundLineNo < 0) foundLineNo = lineStarts.length - 1;
    let result = "";
    const lineNoLength = Math.min(mark.line + options.linesAfter, lineEnds.length).toString().length;
    const maxLineLength = options.maxLength - (options.indent + lineNoLength + 3);
    for (let i = 1; i <= options.linesBefore; i++) {
      if (foundLineNo - i < 0) break;
      const line2 = getLine(mark.buffer, lineStarts[foundLineNo - i], lineEnds[foundLineNo - i], mark.position - (lineStarts[foundLineNo] - lineStarts[foundLineNo - i]), maxLineLength);
      result = common.repeat(" ", options.indent) + padStart((mark.line - i + 1).toString(), lineNoLength) + " | " + line2.str + "\n" + result;
    }
    const line = getLine(mark.buffer, lineStarts[foundLineNo], lineEnds[foundLineNo], mark.position, maxLineLength);
    result += common.repeat(" ", options.indent) + padStart((mark.line + 1).toString(), lineNoLength) + " | " + line.str + "\n";
    result += common.repeat("-", options.indent + lineNoLength + 3 + line.pos) + "^\n";
    for (let i = 1; i <= options.linesAfter; i++) {
      if (foundLineNo + i >= lineEnds.length) break;
      const line2 = getLine(mark.buffer, lineStarts[foundLineNo + i], lineEnds[foundLineNo + i], mark.position - (lineStarts[foundLineNo] - lineStarts[foundLineNo + i]), maxLineLength);
      result += common.repeat(" ", options.indent) + padStart((mark.line + i + 1).toString(), lineNoLength) + " | " + line2.str + "\n";
    }
    return result.replace(/\n$/, "");
  }
  module2.exports = makeSnippet;
}));
var require_type = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var YAMLException2 = require_exception();
  var TYPE_CONSTRUCTOR_OPTIONS = [
    "kind",
    "multi",
    "resolve",
    "construct",
    "instanceOf",
    "predicate",
    "represent",
    "representName",
    "defaultStyle",
    "styleAliases"
  ];
  var YAML_NODE_KINDS = [
    "scalar",
    "sequence",
    "mapping"
  ];
  function compileStyleAliases(map) {
    const result = {};
    if (map !== null) Object.keys(map).forEach(function(style) {
      map[style].forEach(function(alias) {
        result[String(alias)] = style;
      });
    });
    return result;
  }
  function Type2(tag, options) {
    options = options || {};
    Object.keys(options).forEach(function(name) {
      if (TYPE_CONSTRUCTOR_OPTIONS.indexOf(name) === -1) throw new YAMLException2('Unknown option "' + name + '" is met in definition of "' + tag + '" YAML type.');
    });
    this.options = options;
    this.tag = tag;
    this.kind = options["kind"] || null;
    this.resolve = options["resolve"] || function() {
      return true;
    };
    this.construct = options["construct"] || function(data) {
      return data;
    };
    this.instanceOf = options["instanceOf"] || null;
    this.predicate = options["predicate"] || null;
    this.represent = options["represent"] || null;
    this.representName = options["representName"] || null;
    this.defaultStyle = options["defaultStyle"] || null;
    this.multi = options["multi"] || false;
    this.styleAliases = compileStyleAliases(options["styleAliases"] || null);
    if (YAML_NODE_KINDS.indexOf(this.kind) === -1) throw new YAMLException2('Unknown kind "' + this.kind + '" is specified for "' + tag + '" YAML type.');
  }
  module2.exports = Type2;
}));
var require_schema = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var YAMLException2 = require_exception();
  var Type2 = require_type();
  function compileList(schema, name) {
    const result = [];
    schema[name].forEach(function(currentType) {
      let newIndex = result.length;
      result.forEach(function(previousType, previousIndex) {
        if (previousType.tag === currentType.tag && previousType.kind === currentType.kind && previousType.multi === currentType.multi) newIndex = previousIndex;
      });
      result[newIndex] = currentType;
    });
    return result;
  }
  function compileMap() {
    const result = {
      scalar: {},
      sequence: {},
      mapping: {},
      fallback: {},
      multi: {
        scalar: [],
        sequence: [],
        mapping: [],
        fallback: []
      }
    };
    function collectType(type) {
      if (type.multi) {
        result.multi[type.kind].push(type);
        result.multi["fallback"].push(type);
      } else result[type.kind][type.tag] = result["fallback"][type.tag] = type;
    }
    for (let index = 0, length = arguments.length; index < length; index += 1) arguments[index].forEach(collectType);
    return result;
  }
  function Schema2(definition) {
    return this.extend(definition);
  }
  Schema2.prototype.extend = function extend(definition) {
    let implicit = [];
    let explicit = [];
    if (definition instanceof Type2) explicit.push(definition);
    else if (Array.isArray(definition)) explicit = explicit.concat(definition);
    else if (definition && (Array.isArray(definition.implicit) || Array.isArray(definition.explicit))) {
      if (definition.implicit) implicit = implicit.concat(definition.implicit);
      if (definition.explicit) explicit = explicit.concat(definition.explicit);
    } else throw new YAMLException2("Schema.extend argument should be a Type, [ Type ], or a schema definition ({ implicit: [...], explicit: [...] })");
    implicit.forEach(function(type) {
      if (!(type instanceof Type2)) throw new YAMLException2("Specified list of YAML types (or a single Type object) contains a non-Type object.");
      if (type.loadKind && type.loadKind !== "scalar") throw new YAMLException2("There is a non-scalar type in the implicit list of a schema. Implicit resolving of such types is not supported.");
      if (type.multi) throw new YAMLException2("There is a multi type in the implicit list of a schema. Multi tags can only be listed as explicit.");
    });
    explicit.forEach(function(type) {
      if (!(type instanceof Type2)) throw new YAMLException2("Specified list of YAML types (or a single Type object) contains a non-Type object.");
    });
    const result = Object.create(Schema2.prototype);
    result.implicit = (this.implicit || []).concat(implicit);
    result.explicit = (this.explicit || []).concat(explicit);
    result.compiledImplicit = compileList(result, "implicit");
    result.compiledExplicit = compileList(result, "explicit");
    result.compiledTypeMap = compileMap(result.compiledImplicit, result.compiledExplicit);
    return result;
  };
  module2.exports = Schema2;
}));
var require_str = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = new (require_type())("tag:yaml.org,2002:str", {
    kind: "scalar",
    construct: function(data) {
      return data !== null ? data : "";
    }
  });
}));
var require_seq = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = new (require_type())("tag:yaml.org,2002:seq", {
    kind: "sequence",
    construct: function(data) {
      return data !== null ? data : [];
    }
  });
}));
var require_map = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = new (require_type())("tag:yaml.org,2002:map", {
    kind: "mapping",
    construct: function(data) {
      return data !== null ? data : {};
    }
  });
}));
var require_failsafe = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = new (require_schema())({ explicit: [
    require_str(),
    require_seq(),
    require_map()
  ] });
}));
var require_null = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  function resolveYamlNull(data) {
    if (data === null) return true;
    const max = data.length;
    return max === 1 && data === "~" || max === 4 && (data === "null" || data === "Null" || data === "NULL");
  }
  function constructYamlNull() {
    return null;
  }
  function isNull(object) {
    return object === null;
  }
  module2.exports = new Type2("tag:yaml.org,2002:null", {
    kind: "scalar",
    resolve: resolveYamlNull,
    construct: constructYamlNull,
    predicate: isNull,
    represent: {
      canonical: function() {
        return "~";
      },
      lowercase: function() {
        return "null";
      },
      uppercase: function() {
        return "NULL";
      },
      camelcase: function() {
        return "Null";
      },
      empty: function() {
        return "";
      }
    },
    defaultStyle: "lowercase"
  });
}));
var require_bool = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  function resolveYamlBoolean(data) {
    if (data === null) return false;
    const max = data.length;
    return max === 4 && (data === "true" || data === "True" || data === "TRUE") || max === 5 && (data === "false" || data === "False" || data === "FALSE");
  }
  function constructYamlBoolean(data) {
    return data === "true" || data === "True" || data === "TRUE";
  }
  function isBoolean(object) {
    return Object.prototype.toString.call(object) === "[object Boolean]";
  }
  module2.exports = new Type2("tag:yaml.org,2002:bool", {
    kind: "scalar",
    resolve: resolveYamlBoolean,
    construct: constructYamlBoolean,
    predicate: isBoolean,
    represent: {
      lowercase: function(object) {
        return object ? "true" : "false";
      },
      uppercase: function(object) {
        return object ? "TRUE" : "FALSE";
      },
      camelcase: function(object) {
        return object ? "True" : "False";
      }
    },
    defaultStyle: "lowercase"
  });
}));
var require_int = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var common = require_common();
  var Type2 = require_type();
  function isHexCode(c) {
    return c >= 48 && c <= 57 || c >= 65 && c <= 70 || c >= 97 && c <= 102;
  }
  function isOctCode(c) {
    return c >= 48 && c <= 55;
  }
  function isDecCode(c) {
    return c >= 48 && c <= 57;
  }
  function resolveYamlInteger(data) {
    if (data === null) return false;
    const max = data.length;
    let index = 0;
    let hasDigits = false;
    if (!max) return false;
    let ch = data[index];
    if (ch === "-" || ch === "+") ch = data[++index];
    if (ch === "0") {
      if (index + 1 === max) return true;
      ch = data[++index];
      if (ch === "b") {
        index++;
        for (; index < max; index++) {
          ch = data[index];
          if (ch !== "0" && ch !== "1") return false;
          hasDigits = true;
        }
        return hasDigits && Number.isFinite(parseYamlInteger(data));
      }
      if (ch === "x") {
        index++;
        for (; index < max; index++) {
          if (!isHexCode(data.charCodeAt(index))) return false;
          hasDigits = true;
        }
        return hasDigits && Number.isFinite(parseYamlInteger(data));
      }
      if (ch === "o") {
        index++;
        for (; index < max; index++) {
          if (!isOctCode(data.charCodeAt(index))) return false;
          hasDigits = true;
        }
        return hasDigits && Number.isFinite(parseYamlInteger(data));
      }
    }
    for (; index < max; index++) {
      if (!isDecCode(data.charCodeAt(index))) return false;
      hasDigits = true;
    }
    if (!hasDigits) return false;
    return Number.isFinite(parseYamlInteger(data));
  }
  function parseYamlInteger(data) {
    let value = data;
    let sign = 1;
    let ch = value[0];
    if (ch === "-" || ch === "+") {
      if (ch === "-") sign = -1;
      value = value.slice(1);
      ch = value[0];
    }
    if (value === "0") return 0;
    if (ch === "0") {
      if (value[1] === "b") return sign * parseInt(value.slice(2), 2);
      if (value[1] === "x") return sign * parseInt(value.slice(2), 16);
      if (value[1] === "o") return sign * parseInt(value.slice(2), 8);
    }
    return sign * parseInt(value, 10);
  }
  function constructYamlInteger(data) {
    return parseYamlInteger(data);
  }
  function isInteger(object) {
    return Object.prototype.toString.call(object) === "[object Number]" && object % 1 === 0 && !common.isNegativeZero(object);
  }
  module2.exports = new Type2("tag:yaml.org,2002:int", {
    kind: "scalar",
    resolve: resolveYamlInteger,
    construct: constructYamlInteger,
    predicate: isInteger,
    represent: {
      binary: function(obj) {
        return obj >= 0 ? "0b" + obj.toString(2) : "-0b" + obj.toString(2).slice(1);
      },
      octal: function(obj) {
        return obj >= 0 ? "0o" + obj.toString(8) : "-0o" + obj.toString(8).slice(1);
      },
      decimal: function(obj) {
        return obj.toString(10);
      },
      hexadecimal: function(obj) {
        return obj >= 0 ? "0x" + obj.toString(16).toUpperCase() : "-0x" + obj.toString(16).toUpperCase().slice(1);
      }
    },
    defaultStyle: "decimal",
    styleAliases: {
      binary: [2, "bin"],
      octal: [8, "oct"],
      decimal: [10, "dec"],
      hexadecimal: [16, "hex"]
    }
  });
}));
var require_float = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var common = require_common();
  var Type2 = require_type();
  var YAML_FLOAT_PATTERN = /* @__PURE__ */ new RegExp("^(?:[-+]?(?:[0-9]+)(?:\\.[0-9]*)?(?:[eE][-+]?[0-9]+)?|\\.[0-9]+(?:[eE][-+]?[0-9]+)?|[-+]?\\.(?:inf|Inf|INF)|\\.(?:nan|NaN|NAN))$");
  var YAML_FLOAT_SPECIAL_PATTERN = /* @__PURE__ */ new RegExp("^(?:[-+]?\\.(?:inf|Inf|INF)|\\.(?:nan|NaN|NAN))$");
  function resolveYamlFloat(data) {
    if (data === null) return false;
    if (!YAML_FLOAT_PATTERN.test(data)) return false;
    if (Number.isFinite(parseFloat(data, 10))) return true;
    return YAML_FLOAT_SPECIAL_PATTERN.test(data);
  }
  function constructYamlFloat(data) {
    let value = data.toLowerCase();
    const sign = value[0] === "-" ? -1 : 1;
    if ("+-".indexOf(value[0]) >= 0) value = value.slice(1);
    if (value === ".inf") return sign === 1 ? Number.POSITIVE_INFINITY : Number.NEGATIVE_INFINITY;
    else if (value === ".nan") return NaN;
    return sign * parseFloat(value, 10);
  }
  var SCIENTIFIC_WITHOUT_DOT = /^[-+]?[0-9]+e/;
  function representYamlFloat(object, style) {
    if (isNaN(object)) switch (style) {
      case "lowercase":
        return ".nan";
      case "uppercase":
        return ".NAN";
      case "camelcase":
        return ".NaN";
    }
    else if (Number.POSITIVE_INFINITY === object) switch (style) {
      case "lowercase":
        return ".inf";
      case "uppercase":
        return ".INF";
      case "camelcase":
        return ".Inf";
    }
    else if (Number.NEGATIVE_INFINITY === object) switch (style) {
      case "lowercase":
        return "-.inf";
      case "uppercase":
        return "-.INF";
      case "camelcase":
        return "-.Inf";
    }
    else if (common.isNegativeZero(object)) return "-0.0";
    const res = object.toString(10);
    return SCIENTIFIC_WITHOUT_DOT.test(res) ? res.replace("e", ".e") : res;
  }
  function isFloat(object) {
    return Object.prototype.toString.call(object) === "[object Number]" && (object % 1 !== 0 || common.isNegativeZero(object));
  }
  module2.exports = new Type2("tag:yaml.org,2002:float", {
    kind: "scalar",
    resolve: resolveYamlFloat,
    construct: constructYamlFloat,
    predicate: isFloat,
    represent: representYamlFloat,
    defaultStyle: "lowercase"
  });
}));
var require_json = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = require_failsafe().extend({ implicit: [
    require_null(),
    require_bool(),
    require_int(),
    require_float()
  ] });
}));
var require_core = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = require_json();
}));
var require_timestamp = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  var YAML_DATE_REGEXP = /* @__PURE__ */ new RegExp("^([0-9][0-9][0-9][0-9])-([0-9][0-9])-([0-9][0-9])$");
  var YAML_TIMESTAMP_REGEXP = /* @__PURE__ */ new RegExp("^([0-9][0-9][0-9][0-9])-([0-9][0-9]?)-([0-9][0-9]?)(?:[Tt]|[ \\t]+)([0-9][0-9]?):([0-9][0-9]):([0-9][0-9])(?:\\.([0-9]*))?(?:[ \\t]*(Z|([-+])([0-9][0-9]?)(?::([0-9][0-9]))?))?$");
  function resolveYamlTimestamp(data) {
    if (data === null) return false;
    if (YAML_DATE_REGEXP.exec(data) !== null) return true;
    if (YAML_TIMESTAMP_REGEXP.exec(data) !== null) return true;
    return false;
  }
  function constructYamlTimestamp(data) {
    let fraction = 0;
    let delta = null;
    let match = YAML_DATE_REGEXP.exec(data);
    if (match === null) match = YAML_TIMESTAMP_REGEXP.exec(data);
    if (match === null) throw new Error("Date resolve error");
    const year = +match[1];
    const month = +match[2] - 1;
    const day = +match[3];
    if (!match[4]) return new Date(Date.UTC(year, month, day));
    const hour = +match[4];
    const minute = +match[5];
    const second = +match[6];
    if (match[7]) {
      fraction = match[7].slice(0, 3);
      while (fraction.length < 3) fraction += "0";
      fraction = +fraction;
    }
    if (match[9]) {
      const tzHour = +match[10];
      const tzMinute = +(match[11] || 0);
      delta = (tzHour * 60 + tzMinute) * 6e4;
      if (match[9] === "-") delta = -delta;
    }
    const date = new Date(Date.UTC(year, month, day, hour, minute, second, fraction));
    if (delta) date.setTime(date.getTime() - delta);
    return date;
  }
  function representYamlTimestamp(object) {
    return object.toISOString();
  }
  module2.exports = new Type2("tag:yaml.org,2002:timestamp", {
    kind: "scalar",
    resolve: resolveYamlTimestamp,
    construct: constructYamlTimestamp,
    instanceOf: Date,
    represent: representYamlTimestamp
  });
}));
var require_merge = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  function resolveYamlMerge(data) {
    return data === "<<" || data === null;
  }
  module2.exports = new Type2("tag:yaml.org,2002:merge", {
    kind: "scalar",
    resolve: resolveYamlMerge
  });
}));
var require_binary = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  var BASE64_MAP = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=\n\r";
  function resolveYamlBinary(data) {
    if (data === null) return false;
    let bitlen = 0;
    const max = data.length;
    const map = BASE64_MAP;
    for (let idx = 0; idx < max; idx++) {
      const code = map.indexOf(data.charAt(idx));
      if (code > 64) continue;
      if (code < 0) return false;
      bitlen += 6;
    }
    return bitlen % 8 === 0;
  }
  function constructYamlBinary(data) {
    const input = data.replace(/[\r\n=]/g, "");
    const max = input.length;
    const map = BASE64_MAP;
    let bits = 0;
    const result = [];
    for (let idx = 0; idx < max; idx++) {
      if (idx % 4 === 0 && idx) {
        result.push(bits >> 16 & 255);
        result.push(bits >> 8 & 255);
        result.push(bits & 255);
      }
      bits = bits << 6 | map.indexOf(input.charAt(idx));
    }
    const tailbits = max % 4 * 6;
    if (tailbits === 0) {
      result.push(bits >> 16 & 255);
      result.push(bits >> 8 & 255);
      result.push(bits & 255);
    } else if (tailbits === 18) {
      result.push(bits >> 10 & 255);
      result.push(bits >> 2 & 255);
    } else if (tailbits === 12) result.push(bits >> 4 & 255);
    return new Uint8Array(result);
  }
  function representYamlBinary(object) {
    let result = "";
    let bits = 0;
    const max = object.length;
    const map = BASE64_MAP;
    for (let idx = 0; idx < max; idx++) {
      if (idx % 3 === 0 && idx) {
        result += map[bits >> 18 & 63];
        result += map[bits >> 12 & 63];
        result += map[bits >> 6 & 63];
        result += map[bits & 63];
      }
      bits = (bits << 8) + object[idx];
    }
    const tail = max % 3;
    if (tail === 0) {
      result += map[bits >> 18 & 63];
      result += map[bits >> 12 & 63];
      result += map[bits >> 6 & 63];
      result += map[bits & 63];
    } else if (tail === 2) {
      result += map[bits >> 10 & 63];
      result += map[bits >> 4 & 63];
      result += map[bits << 2 & 63];
      result += map[64];
    } else if (tail === 1) {
      result += map[bits >> 2 & 63];
      result += map[bits << 4 & 63];
      result += map[64];
      result += map[64];
    }
    return result;
  }
  function isBinary(obj) {
    return Object.prototype.toString.call(obj) === "[object Uint8Array]";
  }
  module2.exports = new Type2("tag:yaml.org,2002:binary", {
    kind: "scalar",
    resolve: resolveYamlBinary,
    construct: constructYamlBinary,
    predicate: isBinary,
    represent: representYamlBinary
  });
}));
var require_omap = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  var _hasOwnProperty = Object.prototype.hasOwnProperty;
  var _toString = Object.prototype.toString;
  function resolveYamlOmap(data) {
    if (data === null) return true;
    const objectKeys = [];
    const object = data;
    for (let index = 0, length = object.length; index < length; index += 1) {
      const pair = object[index];
      let pairHasKey = false;
      if (_toString.call(pair) !== "[object Object]") return false;
      let pairKey;
      for (pairKey in pair) if (_hasOwnProperty.call(pair, pairKey)) if (!pairHasKey) pairHasKey = true;
      else return false;
      if (!pairHasKey) return false;
      if (objectKeys.indexOf(pairKey) === -1) objectKeys.push(pairKey);
      else return false;
    }
    return true;
  }
  function constructYamlOmap(data) {
    return data !== null ? data : [];
  }
  module2.exports = new Type2("tag:yaml.org,2002:omap", {
    kind: "sequence",
    resolve: resolveYamlOmap,
    construct: constructYamlOmap
  });
}));
var require_pairs = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  var _toString = Object.prototype.toString;
  function resolveYamlPairs(data) {
    if (data === null) return true;
    const object = data;
    const result = new Array(object.length);
    for (let index = 0, length = object.length; index < length; index += 1) {
      const pair = object[index];
      if (_toString.call(pair) !== "[object Object]") return false;
      const keys = Object.keys(pair);
      if (keys.length !== 1) return false;
      result[index] = [keys[0], pair[keys[0]]];
    }
    return true;
  }
  function constructYamlPairs(data) {
    if (data === null) return [];
    const object = data;
    const result = new Array(object.length);
    for (let index = 0, length = object.length; index < length; index += 1) {
      const pair = object[index];
      const keys = Object.keys(pair);
      result[index] = [keys[0], pair[keys[0]]];
    }
    return result;
  }
  module2.exports = new Type2("tag:yaml.org,2002:pairs", {
    kind: "sequence",
    resolve: resolveYamlPairs,
    construct: constructYamlPairs
  });
}));
var require_set = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var Type2 = require_type();
  var _hasOwnProperty = Object.prototype.hasOwnProperty;
  function resolveYamlSet(data) {
    if (data === null) return true;
    const object = data;
    for (const key in object) if (_hasOwnProperty.call(object, key)) {
      if (object[key] !== null) return false;
    }
    return true;
  }
  function constructYamlSet(data) {
    return data !== null ? data : {};
  }
  module2.exports = new Type2("tag:yaml.org,2002:set", {
    kind: "mapping",
    resolve: resolveYamlSet,
    construct: constructYamlSet
  });
}));
var require_default = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  module2.exports = require_core().extend({
    implicit: [require_timestamp(), require_merge()],
    explicit: [
      require_binary(),
      require_omap(),
      require_pairs(),
      require_set()
    ]
  });
}));
var require_loader = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var common = require_common();
  var YAMLException2 = require_exception();
  var makeSnippet = require_snippet();
  var DEFAULT_SCHEMA2 = require_default();
  var _hasOwnProperty = Object.prototype.hasOwnProperty;
  var CONTEXT_FLOW_IN = 1;
  var CONTEXT_FLOW_OUT = 2;
  var CONTEXT_BLOCK_IN = 3;
  var CONTEXT_BLOCK_OUT = 4;
  var CHOMPING_CLIP = 1;
  var CHOMPING_STRIP = 2;
  var CHOMPING_KEEP = 3;
  var PATTERN_NON_PRINTABLE = /[\x00-\x08\x0B\x0C\x0E-\x1F\x7F-\x84\x86-\x9F\uFFFE\uFFFF]|[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?:[^\uD800-\uDBFF]|^)[\uDC00-\uDFFF]/;
  var PATTERN_NON_ASCII_LINE_BREAKS = /[\x85\u2028\u2029]/;
  var PATTERN_FLOW_INDICATORS = /[,\[\]{}]/;
  var PATTERN_TAG_HANDLE = /^(?:!|!!|![0-9A-Za-z-]+!)$/;
  var PATTERN_TAG_URI = /^(?:!|[^,\[\]{}])(?:%[0-9a-f]{2}|[0-9a-z\-#;/?:@&=+$,_.!~*'()\[\]])*$/i;
  function _class(obj) {
    return Object.prototype.toString.call(obj);
  }
  function isEol(c) {
    return c === 10 || c === 13;
  }
  function isWhiteSpace(c) {
    return c === 9 || c === 32;
  }
  function isWsOrEol(c) {
    return c === 9 || c === 32 || c === 10 || c === 13;
  }
  function isFlowIndicator(c) {
    return c === 44 || c === 91 || c === 93 || c === 123 || c === 125;
  }
  function fromHexCode(c) {
    if (c >= 48 && c <= 57) return c - 48;
    const lc = c | 32;
    if (lc >= 97 && lc <= 102) return lc - 97 + 10;
    return -1;
  }
  function escapedHexLen(c) {
    if (c === 120) return 2;
    if (c === 117) return 4;
    if (c === 85) return 8;
    return 0;
  }
  function fromDecimalCode(c) {
    if (c >= 48 && c <= 57) return c - 48;
    return -1;
  }
  function simpleEscapeSequence(c) {
    switch (c) {
      case 48:
        return "\0";
      case 97:
        return "\x07";
      case 98:
        return "\b";
      case 116:
        return "	";
      case 9:
        return "	";
      case 110:
        return "\n";
      case 118:
        return "\v";
      case 102:
        return "\f";
      case 114:
        return "\r";
      case 101:
        return "\x1B";
      case 32:
        return " ";
      case 34:
        return '"';
      case 47:
        return "/";
      case 92:
        return "\\";
      case 78:
        return "\x85";
      case 95:
        return "\xA0";
      case 76:
        return "\u2028";
      case 80:
        return "\u2029";
      default:
        return "";
    }
  }
  function charFromCodepoint(c) {
    if (c <= 65535) return String.fromCharCode(c);
    return String.fromCharCode((c - 65536 >> 10) + 55296, (c - 65536 & 1023) + 56320);
  }
  function setProperty(object, key, value) {
    if (key === "__proto__") Object.defineProperty(object, key, {
      configurable: true,
      enumerable: true,
      writable: true,
      value
    });
    else object[key] = value;
  }
  var simpleEscapeCheck = new Array(256);
  var simpleEscapeMap = new Array(256);
  for (let i = 0; i < 256; i++) {
    simpleEscapeCheck[i] = simpleEscapeSequence(i) ? 1 : 0;
    simpleEscapeMap[i] = simpleEscapeSequence(i);
  }
  function State(input, options) {
    this.input = input;
    this.filename = options["filename"] || null;
    this.schema = options["schema"] || DEFAULT_SCHEMA2;
    this.onWarning = options["onWarning"] || null;
    this.legacy = options["legacy"] || false;
    this.json = options["json"] || false;
    this.listener = options["listener"] || null;
    this.maxDepth = typeof options["maxDepth"] === "number" ? options["maxDepth"] : 100;
    this.maxMergeSeqLength = typeof options["maxMergeSeqLength"] === "number" ? options["maxMergeSeqLength"] : 20;
    this.implicitTypes = this.schema.compiledImplicit;
    this.typeMap = this.schema.compiledTypeMap;
    this.length = input.length;
    this.position = 0;
    this.line = 0;
    this.lineStart = 0;
    this.lineIndent = 0;
    this.depth = 0;
    this.firstTabInLine = -1;
    this.documents = [];
    this.anchorMapTransactions = [];
  }
  function generateError(state, message) {
    const mark = {
      name: state.filename,
      buffer: state.input.slice(0, -1),
      position: state.position,
      line: state.line,
      column: state.position - state.lineStart
    };
    mark.snippet = makeSnippet(mark);
    return new YAMLException2(message, mark);
  }
  function throwError(state, message) {
    throw generateError(state, message);
  }
  function throwWarning(state, message) {
    if (state.onWarning) state.onWarning.call(null, generateError(state, message));
  }
  function storeAnchor(state, name, value) {
    const transactions = state.anchorMapTransactions;
    if (transactions.length !== 0) {
      const transaction = transactions[transactions.length - 1];
      if (!_hasOwnProperty.call(transaction, name)) transaction[name] = {
        existed: _hasOwnProperty.call(state.anchorMap, name),
        value: state.anchorMap[name]
      };
    }
    state.anchorMap[name] = value;
  }
  function beginAnchorTransaction(state) {
    state.anchorMapTransactions.push(/* @__PURE__ */ Object.create(null));
  }
  function commitAnchorTransaction(state) {
    const transaction = state.anchorMapTransactions.pop();
    const transactions = state.anchorMapTransactions;
    if (transactions.length === 0) return;
    const parent = transactions[transactions.length - 1];
    const names = Object.keys(transaction);
    for (let index = 0, length = names.length; index < length; index += 1) {
      const name = names[index];
      if (!_hasOwnProperty.call(parent, name)) parent[name] = transaction[name];
    }
  }
  function rollbackAnchorTransaction(state) {
    const transaction = state.anchorMapTransactions.pop();
    const names = Object.keys(transaction);
    for (let index = names.length - 1; index >= 0; index -= 1) {
      const entry = transaction[names[index]];
      if (entry.existed) state.anchorMap[names[index]] = entry.value;
      else delete state.anchorMap[names[index]];
    }
  }
  function snapshotState(state) {
    return {
      position: state.position,
      line: state.line,
      lineStart: state.lineStart,
      lineIndent: state.lineIndent,
      firstTabInLine: state.firstTabInLine,
      tag: state.tag,
      anchor: state.anchor,
      kind: state.kind,
      result: state.result
    };
  }
  function restoreState(state, snapshot) {
    state.position = snapshot.position;
    state.line = snapshot.line;
    state.lineStart = snapshot.lineStart;
    state.lineIndent = snapshot.lineIndent;
    state.firstTabInLine = snapshot.firstTabInLine;
    state.tag = snapshot.tag;
    state.anchor = snapshot.anchor;
    state.kind = snapshot.kind;
    state.result = snapshot.result;
  }
  var directiveHandlers = {
    YAML: function handleYamlDirective(state, name, args) {
      if (state.version !== null) throwError(state, "duplication of %YAML directive");
      if (args.length !== 1) throwError(state, "YAML directive accepts exactly one argument");
      const match = /^([0-9]+)\.([0-9]+)$/.exec(args[0]);
      if (match === null) throwError(state, "ill-formed argument of the YAML directive");
      const major = parseInt(match[1], 10);
      const minor = parseInt(match[2], 10);
      if (major !== 1) throwError(state, "unacceptable YAML version of the document");
      state.version = args[0];
      state.checkLineBreaks = minor < 2;
      if (minor !== 1 && minor !== 2) throwWarning(state, "unsupported YAML version of the document");
    },
    TAG: function handleTagDirective(state, name, args) {
      let prefix;
      if (args.length !== 2) throwError(state, "TAG directive accepts exactly two arguments");
      const handle = args[0];
      prefix = args[1];
      if (!PATTERN_TAG_HANDLE.test(handle)) throwError(state, "ill-formed tag handle (first argument) of the TAG directive");
      if (_hasOwnProperty.call(state.tagMap, handle)) throwError(state, 'there is a previously declared suffix for "' + handle + '" tag handle');
      if (!PATTERN_TAG_URI.test(prefix)) throwError(state, "ill-formed tag prefix (second argument) of the TAG directive");
      try {
        prefix = decodeURIComponent(prefix);
      } catch (err) {
        throwError(state, "tag prefix is malformed: " + prefix);
      }
      state.tagMap[handle] = prefix;
    }
  };
  function captureSegment(state, start, end, checkJson) {
    if (start < end) {
      const _result = state.input.slice(start, end);
      if (checkJson) for (let _position = 0, _length = _result.length; _position < _length; _position += 1) {
        const _character = _result.charCodeAt(_position);
        if (!(_character === 9 || _character >= 32 && _character <= 1114111)) throwError(state, "expected valid JSON character");
      }
      else if (PATTERN_NON_PRINTABLE.test(_result)) throwError(state, "the stream contains non-printable characters");
      state.result += _result;
    }
  }
  function mergeMappings(state, destination, source, overridableKeys) {
    if (!common.isObject(source)) throwError(state, "cannot merge mappings; the provided source object is unacceptable");
    const sourceKeys = Object.keys(source);
    for (let index = 0, quantity = sourceKeys.length; index < quantity; index += 1) {
      const key = sourceKeys[index];
      if (!_hasOwnProperty.call(destination, key)) {
        setProperty(destination, key, source[key]);
        overridableKeys[key] = true;
      }
    }
  }
  function storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, valueNode, startLine, startLineStart, startPos) {
    if (Array.isArray(keyNode)) {
      keyNode = Array.prototype.slice.call(keyNode);
      for (let index = 0, quantity = keyNode.length; index < quantity; index += 1) {
        if (Array.isArray(keyNode[index])) throwError(state, "nested arrays are not supported inside keys");
        if (typeof keyNode === "object" && _class(keyNode[index]) === "[object Object]") keyNode[index] = "[object Object]";
      }
    }
    if (typeof keyNode === "object" && _class(keyNode) === "[object Object]") keyNode = "[object Object]";
    keyNode = String(keyNode);
    if (_result === null) _result = {};
    if (keyTag === "tag:yaml.org,2002:merge") if (Array.isArray(valueNode)) {
      if (valueNode.length > state.maxMergeSeqLength) throwError(state, "merge sequence length exceeded maxMergeSeqLength (" + state.maxMergeSeqLength + ")");
      const seen = /* @__PURE__ */ new Set();
      for (let index = 0, quantity = valueNode.length; index < quantity; index += 1) {
        const src = valueNode[index];
        if (seen.has(src)) continue;
        seen.add(src);
        mergeMappings(state, _result, src, overridableKeys);
      }
    } else mergeMappings(state, _result, valueNode, overridableKeys);
    else {
      if (!state.json && !_hasOwnProperty.call(overridableKeys, keyNode) && _hasOwnProperty.call(_result, keyNode)) {
        state.line = startLine || state.line;
        state.lineStart = startLineStart || state.lineStart;
        state.position = startPos || state.position;
        throwError(state, "duplicated mapping key");
      }
      setProperty(_result, keyNode, valueNode);
      delete overridableKeys[keyNode];
    }
    return _result;
  }
  function readLineBreak(state) {
    const ch = state.input.charCodeAt(state.position);
    if (ch === 10) state.position++;
    else if (ch === 13) {
      state.position++;
      if (state.input.charCodeAt(state.position) === 10) state.position++;
    } else throwError(state, "a line break is expected");
    state.line += 1;
    state.lineStart = state.position;
    state.firstTabInLine = -1;
  }
  function skipSeparationSpace(state, allowComments, checkIndent) {
    let lineBreaks = 0;
    let ch = state.input.charCodeAt(state.position);
    while (ch !== 0) {
      while (isWhiteSpace(ch)) {
        if (ch === 9 && state.firstTabInLine === -1) state.firstTabInLine = state.position;
        ch = state.input.charCodeAt(++state.position);
      }
      if (allowComments && ch === 35) do
        ch = state.input.charCodeAt(++state.position);
      while (ch !== 10 && ch !== 13 && ch !== 0);
      if (isEol(ch)) {
        readLineBreak(state);
        ch = state.input.charCodeAt(state.position);
        lineBreaks++;
        state.lineIndent = 0;
        while (ch === 32) {
          state.lineIndent++;
          ch = state.input.charCodeAt(++state.position);
        }
      } else break;
    }
    if (checkIndent !== -1 && lineBreaks !== 0 && state.lineIndent < checkIndent) throwWarning(state, "deficient indentation");
    return lineBreaks;
  }
  function testDocumentSeparator(state) {
    let _position = state.position;
    let ch = state.input.charCodeAt(_position);
    if ((ch === 45 || ch === 46) && ch === state.input.charCodeAt(_position + 1) && ch === state.input.charCodeAt(_position + 2)) {
      _position += 3;
      ch = state.input.charCodeAt(_position);
      if (ch === 0 || isWsOrEol(ch)) return true;
    }
    return false;
  }
  function writeFoldedLines(state, count) {
    if (count === 1) state.result += " ";
    else if (count > 1) state.result += common.repeat("\n", count - 1);
  }
  function readPlainScalar(state, nodeIndent, withinFlowCollection) {
    let captureStart;
    let captureEnd;
    let hasPendingContent;
    let _line;
    let _lineStart;
    let _lineIndent;
    const _kind = state.kind;
    const _result = state.result;
    let ch = state.input.charCodeAt(state.position);
    if (isWsOrEol(ch) || isFlowIndicator(ch) || ch === 35 || ch === 38 || ch === 42 || ch === 33 || ch === 124 || ch === 62 || ch === 39 || ch === 34 || ch === 37 || ch === 64 || ch === 96) return false;
    if (ch === 63 || ch === 45) {
      const following = state.input.charCodeAt(state.position + 1);
      if (isWsOrEol(following) || withinFlowCollection && isFlowIndicator(following)) return false;
    }
    state.kind = "scalar";
    state.result = "";
    captureStart = captureEnd = state.position;
    hasPendingContent = false;
    while (ch !== 0) {
      if (ch === 58) {
        const following = state.input.charCodeAt(state.position + 1);
        if (isWsOrEol(following) || withinFlowCollection && isFlowIndicator(following)) break;
      } else if (ch === 35) {
        if (isWsOrEol(state.input.charCodeAt(state.position - 1))) break;
      } else if (state.position === state.lineStart && testDocumentSeparator(state) || withinFlowCollection && isFlowIndicator(ch)) break;
      else if (isEol(ch)) {
        _line = state.line;
        _lineStart = state.lineStart;
        _lineIndent = state.lineIndent;
        skipSeparationSpace(state, false, -1);
        if (state.lineIndent >= nodeIndent) {
          hasPendingContent = true;
          ch = state.input.charCodeAt(state.position);
          continue;
        } else {
          state.position = captureEnd;
          state.line = _line;
          state.lineStart = _lineStart;
          state.lineIndent = _lineIndent;
          break;
        }
      }
      if (hasPendingContent) {
        captureSegment(state, captureStart, captureEnd, false);
        writeFoldedLines(state, state.line - _line);
        captureStart = captureEnd = state.position;
        hasPendingContent = false;
      }
      if (!isWhiteSpace(ch)) captureEnd = state.position + 1;
      ch = state.input.charCodeAt(++state.position);
    }
    captureSegment(state, captureStart, captureEnd, false);
    if (state.result) return true;
    state.kind = _kind;
    state.result = _result;
    return false;
  }
  function readSingleQuotedScalar(state, nodeIndent) {
    let captureStart;
    let captureEnd;
    let ch = state.input.charCodeAt(state.position);
    if (ch !== 39) return false;
    state.kind = "scalar";
    state.result = "";
    state.position++;
    captureStart = captureEnd = state.position;
    while ((ch = state.input.charCodeAt(state.position)) !== 0) if (ch === 39) {
      captureSegment(state, captureStart, state.position, true);
      ch = state.input.charCodeAt(++state.position);
      if (ch === 39) {
        captureStart = state.position;
        state.position++;
        captureEnd = state.position;
      } else return true;
    } else if (isEol(ch)) {
      captureSegment(state, captureStart, captureEnd, true);
      writeFoldedLines(state, skipSeparationSpace(state, false, nodeIndent));
      captureStart = captureEnd = state.position;
    } else if (state.position === state.lineStart && testDocumentSeparator(state)) throwError(state, "unexpected end of the document within a single quoted scalar");
    else {
      state.position++;
      if (!isWhiteSpace(ch)) captureEnd = state.position;
    }
    throwError(state, "unexpected end of the stream within a single quoted scalar");
  }
  function readDoubleQuotedScalar(state, nodeIndent) {
    let captureStart;
    let captureEnd;
    let tmp;
    let ch = state.input.charCodeAt(state.position);
    if (ch !== 34) return false;
    state.kind = "scalar";
    state.result = "";
    state.position++;
    captureStart = captureEnd = state.position;
    while ((ch = state.input.charCodeAt(state.position)) !== 0) if (ch === 34) {
      captureSegment(state, captureStart, state.position, true);
      state.position++;
      return true;
    } else if (ch === 92) {
      captureSegment(state, captureStart, state.position, true);
      ch = state.input.charCodeAt(++state.position);
      if (isEol(ch)) skipSeparationSpace(state, false, nodeIndent);
      else if (ch < 256 && simpleEscapeCheck[ch]) {
        state.result += simpleEscapeMap[ch];
        state.position++;
      } else if ((tmp = escapedHexLen(ch)) > 0) {
        let hexLength = tmp;
        let hexResult = 0;
        for (; hexLength > 0; hexLength--) {
          ch = state.input.charCodeAt(++state.position);
          if ((tmp = fromHexCode(ch)) >= 0) hexResult = (hexResult << 4) + tmp;
          else throwError(state, "expected hexadecimal character");
        }
        state.result += charFromCodepoint(hexResult);
        state.position++;
      } else throwError(state, "unknown escape sequence");
      captureStart = captureEnd = state.position;
    } else if (isEol(ch)) {
      captureSegment(state, captureStart, captureEnd, true);
      writeFoldedLines(state, skipSeparationSpace(state, false, nodeIndent));
      captureStart = captureEnd = state.position;
    } else if (state.position === state.lineStart && testDocumentSeparator(state)) throwError(state, "unexpected end of the document within a double quoted scalar");
    else {
      state.position++;
      if (!isWhiteSpace(ch)) captureEnd = state.position;
    }
    throwError(state, "unexpected end of the stream within a double quoted scalar");
  }
  function readFlowCollection(state, nodeIndent) {
    let readNext = true;
    let _line;
    let _lineStart;
    let _pos;
    const _tag = state.tag;
    let _result;
    const _anchor = state.anchor;
    let terminator;
    let isPair;
    let isExplicitPair;
    let isMapping;
    const overridableKeys = /* @__PURE__ */ Object.create(null);
    let keyNode;
    let keyTag;
    let valueNode;
    let ch = state.input.charCodeAt(state.position);
    if (ch === 91) {
      terminator = 93;
      isMapping = false;
      _result = [];
    } else if (ch === 123) {
      terminator = 125;
      isMapping = true;
      _result = {};
    } else return false;
    if (state.anchor !== null) storeAnchor(state, state.anchor, _result);
    ch = state.input.charCodeAt(++state.position);
    while (ch !== 0) {
      skipSeparationSpace(state, true, nodeIndent);
      ch = state.input.charCodeAt(state.position);
      if (ch === terminator) {
        state.position++;
        state.tag = _tag;
        state.anchor = _anchor;
        state.kind = isMapping ? "mapping" : "sequence";
        state.result = _result;
        return true;
      } else if (!readNext) throwError(state, "missed comma between flow collection entries");
      else if (ch === 44) throwError(state, "expected the node content, but found ','");
      keyTag = keyNode = valueNode = null;
      isPair = isExplicitPair = false;
      if (ch === 63) {
        if (isWsOrEol(state.input.charCodeAt(state.position + 1))) {
          isPair = isExplicitPair = true;
          state.position++;
          skipSeparationSpace(state, true, nodeIndent);
        }
      }
      _line = state.line;
      _lineStart = state.lineStart;
      _pos = state.position;
      composeNode(state, nodeIndent, CONTEXT_FLOW_IN, false, true);
      keyTag = state.tag;
      keyNode = state.result;
      skipSeparationSpace(state, true, nodeIndent);
      ch = state.input.charCodeAt(state.position);
      if ((isExplicitPair || state.line === _line) && ch === 58) {
        isPair = true;
        ch = state.input.charCodeAt(++state.position);
        skipSeparationSpace(state, true, nodeIndent);
        composeNode(state, nodeIndent, CONTEXT_FLOW_IN, false, true);
        valueNode = state.result;
      }
      if (isMapping) storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, valueNode, _line, _lineStart, _pos);
      else if (isPair) _result.push(storeMappingPair(state, null, overridableKeys, keyTag, keyNode, valueNode, _line, _lineStart, _pos));
      else _result.push(keyNode);
      skipSeparationSpace(state, true, nodeIndent);
      ch = state.input.charCodeAt(state.position);
      if (ch === 44) {
        readNext = true;
        ch = state.input.charCodeAt(++state.position);
      } else readNext = false;
    }
    throwError(state, "unexpected end of the stream within a flow collection");
  }
  function readBlockScalar(state, nodeIndent) {
    let folding;
    let chomping = CHOMPING_CLIP;
    let didReadContent = false;
    let detectedIndent = false;
    let textIndent = nodeIndent;
    let emptyLines = 0;
    let atMoreIndented = false;
    let tmp;
    let ch = state.input.charCodeAt(state.position);
    if (ch === 124) folding = false;
    else if (ch === 62) folding = true;
    else return false;
    state.kind = "scalar";
    state.result = "";
    while (ch !== 0) {
      ch = state.input.charCodeAt(++state.position);
      if (ch === 43 || ch === 45) if (CHOMPING_CLIP === chomping) chomping = ch === 43 ? CHOMPING_KEEP : CHOMPING_STRIP;
      else throwError(state, "repeat of a chomping mode identifier");
      else if ((tmp = fromDecimalCode(ch)) >= 0) if (tmp === 0) throwError(state, "bad explicit indentation width of a block scalar; it cannot be less than one");
      else if (!detectedIndent) {
        textIndent = nodeIndent + tmp - 1;
        detectedIndent = true;
      } else throwError(state, "repeat of an indentation width identifier");
      else break;
    }
    if (isWhiteSpace(ch)) {
      do
        ch = state.input.charCodeAt(++state.position);
      while (isWhiteSpace(ch));
      if (ch === 35) do
        ch = state.input.charCodeAt(++state.position);
      while (!isEol(ch) && ch !== 0);
    }
    while (ch !== 0) {
      readLineBreak(state);
      state.lineIndent = 0;
      ch = state.input.charCodeAt(state.position);
      while ((!detectedIndent || state.lineIndent < textIndent) && ch === 32) {
        state.lineIndent++;
        ch = state.input.charCodeAt(++state.position);
      }
      if (!detectedIndent && state.lineIndent > textIndent) textIndent = state.lineIndent;
      if (isEol(ch)) {
        emptyLines++;
        continue;
      }
      if (!detectedIndent && textIndent === 0) throwError(state, "missing indentation for block scalar");
      if (state.lineIndent < textIndent) {
        if (chomping === CHOMPING_KEEP) state.result += common.repeat("\n", didReadContent ? 1 + emptyLines : emptyLines);
        else if (chomping === CHOMPING_CLIP) {
          if (didReadContent) state.result += "\n";
        }
        break;
      }
      if (folding) if (isWhiteSpace(ch)) {
        atMoreIndented = true;
        state.result += common.repeat("\n", didReadContent ? 1 + emptyLines : emptyLines);
      } else if (atMoreIndented) {
        atMoreIndented = false;
        state.result += common.repeat("\n", emptyLines + 1);
      } else if (emptyLines === 0) {
        if (didReadContent) state.result += " ";
      } else state.result += common.repeat("\n", emptyLines);
      else state.result += common.repeat("\n", didReadContent ? 1 + emptyLines : emptyLines);
      didReadContent = true;
      detectedIndent = true;
      emptyLines = 0;
      const captureStart = state.position;
      while (!isEol(ch) && ch !== 0) ch = state.input.charCodeAt(++state.position);
      captureSegment(state, captureStart, state.position, false);
    }
    return true;
  }
  function readBlockSequence(state, nodeIndent) {
    const _tag = state.tag;
    const _anchor = state.anchor;
    const _result = [];
    let detected = false;
    if (state.firstTabInLine !== -1) return false;
    if (state.anchor !== null) storeAnchor(state, state.anchor, _result);
    let ch = state.input.charCodeAt(state.position);
    while (ch !== 0) {
      if (state.firstTabInLine !== -1) {
        state.position = state.firstTabInLine;
        throwError(state, "tab characters must not be used in indentation");
      }
      if (ch !== 45) break;
      if (!isWsOrEol(state.input.charCodeAt(state.position + 1))) break;
      detected = true;
      state.position++;
      if (skipSeparationSpace(state, true, -1)) {
        if (state.lineIndent <= nodeIndent) {
          _result.push(null);
          ch = state.input.charCodeAt(state.position);
          continue;
        }
      }
      const _line = state.line;
      composeNode(state, nodeIndent, CONTEXT_BLOCK_IN, false, true);
      _result.push(state.result);
      skipSeparationSpace(state, true, -1);
      ch = state.input.charCodeAt(state.position);
      if ((state.line === _line || state.lineIndent > nodeIndent) && ch !== 0) throwError(state, "bad indentation of a sequence entry");
      else if (state.lineIndent < nodeIndent) break;
    }
    if (detected) {
      state.tag = _tag;
      state.anchor = _anchor;
      state.kind = "sequence";
      state.result = _result;
      return true;
    }
    return false;
  }
  function readBlockMapping(state, nodeIndent, flowIndent) {
    let allowCompact;
    let _keyLine;
    let _keyLineStart;
    let _keyPos;
    const _tag = state.tag;
    const _anchor = state.anchor;
    const _result = {};
    const overridableKeys = /* @__PURE__ */ Object.create(null);
    let keyTag = null;
    let keyNode = null;
    let valueNode = null;
    let atExplicitKey = false;
    let detected = false;
    if (state.firstTabInLine !== -1) return false;
    if (state.anchor !== null) storeAnchor(state, state.anchor, _result);
    let ch = state.input.charCodeAt(state.position);
    while (ch !== 0) {
      if (!atExplicitKey && state.firstTabInLine !== -1) {
        state.position = state.firstTabInLine;
        throwError(state, "tab characters must not be used in indentation");
      }
      const following = state.input.charCodeAt(state.position + 1);
      const _line = state.line;
      if ((ch === 63 || ch === 58) && isWsOrEol(following)) {
        if (ch === 63) {
          if (atExplicitKey) {
            storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, null, _keyLine, _keyLineStart, _keyPos);
            keyTag = keyNode = valueNode = null;
          }
          detected = true;
          atExplicitKey = true;
          allowCompact = true;
        } else if (atExplicitKey) {
          atExplicitKey = false;
          allowCompact = true;
        } else throwError(state, "incomplete explicit mapping pair; a key node is missed; or followed by a non-tabulated empty line");
        state.position += 1;
        ch = following;
      } else {
        _keyLine = state.line;
        _keyLineStart = state.lineStart;
        _keyPos = state.position;
        if (!composeNode(state, flowIndent, CONTEXT_FLOW_OUT, false, true)) break;
        if (state.line === _line) {
          ch = state.input.charCodeAt(state.position);
          while (isWhiteSpace(ch)) ch = state.input.charCodeAt(++state.position);
          if (ch === 58) {
            ch = state.input.charCodeAt(++state.position);
            if (!isWsOrEol(ch)) throwError(state, "a whitespace character is expected after the key-value separator within a block mapping");
            if (atExplicitKey) {
              storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, null, _keyLine, _keyLineStart, _keyPos);
              keyTag = keyNode = valueNode = null;
            }
            detected = true;
            atExplicitKey = false;
            allowCompact = false;
            keyTag = state.tag;
            keyNode = state.result;
          } else if (detected) throwError(state, "can not read an implicit mapping pair; a colon is missed");
          else {
            state.tag = _tag;
            state.anchor = _anchor;
            return true;
          }
        } else if (detected) throwError(state, "can not read a block mapping entry; a multiline key may not be an implicit key");
        else {
          state.tag = _tag;
          state.anchor = _anchor;
          return true;
        }
      }
      if (state.line === _line || state.lineIndent > nodeIndent) {
        if (atExplicitKey) {
          _keyLine = state.line;
          _keyLineStart = state.lineStart;
          _keyPos = state.position;
        }
        if (composeNode(state, nodeIndent, CONTEXT_BLOCK_OUT, true, allowCompact)) if (atExplicitKey) keyNode = state.result;
        else valueNode = state.result;
        if (!atExplicitKey) {
          storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, valueNode, _keyLine, _keyLineStart, _keyPos);
          keyTag = keyNode = valueNode = null;
        }
        skipSeparationSpace(state, true, -1);
        ch = state.input.charCodeAt(state.position);
      }
      if ((state.line === _line || state.lineIndent > nodeIndent) && ch !== 0) throwError(state, "bad indentation of a mapping entry");
      else if (state.lineIndent < nodeIndent) break;
    }
    if (atExplicitKey) storeMappingPair(state, _result, overridableKeys, keyTag, keyNode, null, _keyLine, _keyLineStart, _keyPos);
    if (detected) {
      state.tag = _tag;
      state.anchor = _anchor;
      state.kind = "mapping";
      state.result = _result;
    }
    return detected;
  }
  function readTagProperty(state) {
    let isVerbatim = false;
    let isNamed = false;
    let tagHandle;
    let tagName;
    let ch = state.input.charCodeAt(state.position);
    if (ch !== 33) return false;
    if (state.tag !== null) throwError(state, "duplication of a tag property");
    ch = state.input.charCodeAt(++state.position);
    if (ch === 60) {
      isVerbatim = true;
      ch = state.input.charCodeAt(++state.position);
    } else if (ch === 33) {
      isNamed = true;
      tagHandle = "!!";
      ch = state.input.charCodeAt(++state.position);
    } else tagHandle = "!";
    let _position = state.position;
    if (isVerbatim) {
      do
        ch = state.input.charCodeAt(++state.position);
      while (ch !== 0 && ch !== 62);
      if (state.position < state.length) {
        tagName = state.input.slice(_position, state.position);
        ch = state.input.charCodeAt(++state.position);
      } else throwError(state, "unexpected end of the stream within a verbatim tag");
    } else {
      while (ch !== 0 && !isWsOrEol(ch)) {
        if (ch === 33) if (!isNamed) {
          tagHandle = state.input.slice(_position - 1, state.position + 1);
          if (!PATTERN_TAG_HANDLE.test(tagHandle)) throwError(state, "named tag handle cannot contain such characters");
          isNamed = true;
          _position = state.position + 1;
        } else throwError(state, "tag suffix cannot contain exclamation marks");
        ch = state.input.charCodeAt(++state.position);
      }
      tagName = state.input.slice(_position, state.position);
      if (PATTERN_FLOW_INDICATORS.test(tagName)) throwError(state, "tag suffix cannot contain flow indicator characters");
    }
    if (tagName && !PATTERN_TAG_URI.test(tagName)) throwError(state, "tag name cannot contain such characters: " + tagName);
    try {
      tagName = decodeURIComponent(tagName);
    } catch (err) {
      throwError(state, "tag name is malformed: " + tagName);
    }
    if (isVerbatim) state.tag = tagName;
    else if (_hasOwnProperty.call(state.tagMap, tagHandle)) state.tag = state.tagMap[tagHandle] + tagName;
    else if (tagHandle === "!") state.tag = "!" + tagName;
    else if (tagHandle === "!!") state.tag = "tag:yaml.org,2002:" + tagName;
    else throwError(state, 'undeclared tag handle "' + tagHandle + '"');
    return true;
  }
  function readAnchorProperty(state) {
    let ch = state.input.charCodeAt(state.position);
    if (ch !== 38) return false;
    if (state.anchor !== null) throwError(state, "duplication of an anchor property");
    ch = state.input.charCodeAt(++state.position);
    const _position = state.position;
    while (ch !== 0 && !isWsOrEol(ch) && !isFlowIndicator(ch)) ch = state.input.charCodeAt(++state.position);
    if (state.position === _position) throwError(state, "name of an anchor node must contain at least one character");
    state.anchor = state.input.slice(_position, state.position);
    return true;
  }
  function readAlias(state) {
    let ch = state.input.charCodeAt(state.position);
    if (ch !== 42) return false;
    ch = state.input.charCodeAt(++state.position);
    const _position = state.position;
    while (ch !== 0 && !isWsOrEol(ch) && !isFlowIndicator(ch)) ch = state.input.charCodeAt(++state.position);
    if (state.position === _position) throwError(state, "name of an alias node must contain at least one character");
    const alias = state.input.slice(_position, state.position);
    if (!_hasOwnProperty.call(state.anchorMap, alias)) throwError(state, 'unidentified alias "' + alias + '"');
    state.result = state.anchorMap[alias];
    skipSeparationSpace(state, true, -1);
    return true;
  }
  function tryReadBlockMappingFromProperty(state, propertyStart, nodeIndent, flowIndent) {
    const fallbackState = snapshotState(state);
    beginAnchorTransaction(state);
    restoreState(state, propertyStart);
    state.tag = null;
    state.anchor = null;
    state.kind = null;
    state.result = null;
    if (readBlockMapping(state, nodeIndent, flowIndent) && state.kind === "mapping") {
      commitAnchorTransaction(state);
      return true;
    }
    rollbackAnchorTransaction(state);
    restoreState(state, fallbackState);
    return false;
  }
  function composeNode(state, parentIndent, nodeContext, allowToSeek, allowCompact) {
    let allowBlockScalars;
    let allowBlockCollections;
    let indentStatus = 1;
    let atNewLine = false;
    let hasContent = false;
    let propertyStart = null;
    let type;
    let flowIndent;
    let blockIndent;
    if (state.depth >= state.maxDepth) throwError(state, "nesting exceeded maxDepth (" + state.maxDepth + ")");
    state.depth += 1;
    if (state.listener !== null) state.listener("open", state);
    state.tag = null;
    state.anchor = null;
    state.kind = null;
    state.result = null;
    const allowBlockStyles = allowBlockScalars = allowBlockCollections = CONTEXT_BLOCK_OUT === nodeContext || CONTEXT_BLOCK_IN === nodeContext;
    if (allowToSeek) {
      if (skipSeparationSpace(state, true, -1)) {
        atNewLine = true;
        if (state.lineIndent > parentIndent) indentStatus = 1;
        else if (state.lineIndent === parentIndent) indentStatus = 0;
        else if (state.lineIndent < parentIndent) indentStatus = -1;
      }
    }
    if (indentStatus === 1) while (true) {
      const ch = state.input.charCodeAt(state.position);
      const propertyState = snapshotState(state);
      if (atNewLine && (ch === 33 && state.tag !== null || ch === 38 && state.anchor !== null)) break;
      if (!readTagProperty(state) && !readAnchorProperty(state)) break;
      if (propertyStart === null) propertyStart = propertyState;
      if (skipSeparationSpace(state, true, -1)) {
        atNewLine = true;
        allowBlockCollections = allowBlockStyles;
        if (state.lineIndent > parentIndent) indentStatus = 1;
        else if (state.lineIndent === parentIndent) indentStatus = 0;
        else if (state.lineIndent < parentIndent) indentStatus = -1;
      } else allowBlockCollections = false;
    }
    if (allowBlockCollections) allowBlockCollections = atNewLine || allowCompact;
    if (indentStatus === 1 || CONTEXT_BLOCK_OUT === nodeContext) {
      if (CONTEXT_FLOW_IN === nodeContext || CONTEXT_FLOW_OUT === nodeContext) flowIndent = parentIndent;
      else flowIndent = parentIndent + 1;
      blockIndent = state.position - state.lineStart;
      if (indentStatus === 1) if (allowBlockCollections && (readBlockSequence(state, blockIndent) || readBlockMapping(state, blockIndent, flowIndent)) || readFlowCollection(state, flowIndent)) hasContent = true;
      else {
        const ch = state.input.charCodeAt(state.position);
        if (propertyStart !== null && allowBlockStyles && !allowBlockCollections && ch !== 124 && ch !== 62 && tryReadBlockMappingFromProperty(state, propertyStart, propertyStart.position - propertyStart.lineStart, flowIndent)) hasContent = true;
        else if (allowBlockScalars && readBlockScalar(state, flowIndent) || readSingleQuotedScalar(state, flowIndent) || readDoubleQuotedScalar(state, flowIndent)) hasContent = true;
        else if (readAlias(state)) {
          hasContent = true;
          if (state.tag !== null || state.anchor !== null) throwError(state, "alias node should not have any properties");
        } else if (readPlainScalar(state, flowIndent, CONTEXT_FLOW_IN === nodeContext)) {
          hasContent = true;
          if (state.tag === null) state.tag = "?";
        }
        if (state.anchor !== null) storeAnchor(state, state.anchor, state.result);
      }
      else if (indentStatus === 0) hasContent = allowBlockCollections && readBlockSequence(state, blockIndent);
    }
    if (state.tag === null) {
      if (state.anchor !== null) storeAnchor(state, state.anchor, state.result);
    } else if (state.tag === "?") {
      if (state.result !== null && state.kind !== "scalar") throwError(state, 'unacceptable node kind for !<?> tag; it should be "scalar", not "' + state.kind + '"');
      for (let typeIndex = 0, typeQuantity = state.implicitTypes.length; typeIndex < typeQuantity; typeIndex += 1) {
        type = state.implicitTypes[typeIndex];
        if (type.resolve(state.result)) {
          state.result = type.construct(state.result);
          state.tag = type.tag;
          if (state.anchor !== null) storeAnchor(state, state.anchor, state.result);
          break;
        }
      }
    } else if (state.tag !== "!") {
      if (_hasOwnProperty.call(state.typeMap[state.kind || "fallback"], state.tag)) type = state.typeMap[state.kind || "fallback"][state.tag];
      else {
        type = null;
        const typeList = state.typeMap.multi[state.kind || "fallback"];
        for (let typeIndex = 0, typeQuantity = typeList.length; typeIndex < typeQuantity; typeIndex += 1) if (state.tag.slice(0, typeList[typeIndex].tag.length) === typeList[typeIndex].tag) {
          type = typeList[typeIndex];
          break;
        }
      }
      if (!type) throwError(state, "unknown tag !<" + state.tag + ">");
      if (state.result !== null && type.kind !== state.kind) throwError(state, "unacceptable node kind for !<" + state.tag + '> tag; it should be "' + type.kind + '", not "' + state.kind + '"');
      if (!type.resolve(state.result, state.tag)) throwError(state, "cannot resolve a node with !<" + state.tag + "> explicit tag");
      else {
        state.result = type.construct(state.result, state.tag);
        if (state.anchor !== null) storeAnchor(state, state.anchor, state.result);
      }
    }
    if (state.listener !== null) state.listener("close", state);
    state.depth -= 1;
    return state.tag !== null || state.anchor !== null || hasContent;
  }
  function readDocument(state) {
    const documentStart = state.position;
    let hasDirectives = false;
    let ch;
    state.version = null;
    state.checkLineBreaks = state.legacy;
    state.tagMap = /* @__PURE__ */ Object.create(null);
    state.anchorMap = /* @__PURE__ */ Object.create(null);
    while ((ch = state.input.charCodeAt(state.position)) !== 0) {
      skipSeparationSpace(state, true, -1);
      ch = state.input.charCodeAt(state.position);
      if (state.lineIndent > 0 || ch !== 37) break;
      hasDirectives = true;
      ch = state.input.charCodeAt(++state.position);
      let _position = state.position;
      while (ch !== 0 && !isWsOrEol(ch)) ch = state.input.charCodeAt(++state.position);
      const directiveName = state.input.slice(_position, state.position);
      const directiveArgs = [];
      if (directiveName.length < 1) throwError(state, "directive name must not be less than one character in length");
      while (ch !== 0) {
        while (isWhiteSpace(ch)) ch = state.input.charCodeAt(++state.position);
        if (ch === 35) {
          do
            ch = state.input.charCodeAt(++state.position);
          while (ch !== 0 && !isEol(ch));
          break;
        }
        if (isEol(ch)) break;
        _position = state.position;
        while (ch !== 0 && !isWsOrEol(ch)) ch = state.input.charCodeAt(++state.position);
        directiveArgs.push(state.input.slice(_position, state.position));
      }
      if (ch !== 0) readLineBreak(state);
      if (_hasOwnProperty.call(directiveHandlers, directiveName)) directiveHandlers[directiveName](state, directiveName, directiveArgs);
      else throwWarning(state, 'unknown document directive "' + directiveName + '"');
    }
    skipSeparationSpace(state, true, -1);
    if (state.lineIndent === 0 && state.input.charCodeAt(state.position) === 45 && state.input.charCodeAt(state.position + 1) === 45 && state.input.charCodeAt(state.position + 2) === 45) {
      state.position += 3;
      skipSeparationSpace(state, true, -1);
    } else if (hasDirectives) throwError(state, "directives end mark is expected");
    composeNode(state, state.lineIndent - 1, CONTEXT_BLOCK_OUT, false, true);
    skipSeparationSpace(state, true, -1);
    if (state.checkLineBreaks && PATTERN_NON_ASCII_LINE_BREAKS.test(state.input.slice(documentStart, state.position))) throwWarning(state, "non-ASCII line breaks are interpreted as content");
    state.documents.push(state.result);
    if (state.position === state.lineStart && testDocumentSeparator(state)) {
      if (state.input.charCodeAt(state.position) === 46) {
        state.position += 3;
        skipSeparationSpace(state, true, -1);
      }
      return;
    }
    if (state.position < state.length - 1) throwError(state, "end of the stream or a document separator is expected");
  }
  function loadDocuments(input, options) {
    input = String(input);
    options = options || {};
    if (input.length !== 0) {
      if (input.charCodeAt(input.length - 1) !== 10 && input.charCodeAt(input.length - 1) !== 13) input += "\n";
      if (input.charCodeAt(0) === 65279) input = input.slice(1);
    }
    const state = new State(input, options);
    const nullpos = input.indexOf("\0");
    if (nullpos !== -1) {
      state.position = nullpos;
      throwError(state, "null byte is not allowed in input");
    }
    state.input += "\0";
    while (state.input.charCodeAt(state.position) === 32) {
      state.lineIndent += 1;
      state.position += 1;
    }
    while (state.position < state.length - 1) readDocument(state);
    return state.documents;
  }
  function loadAll2(input, iterator, options) {
    if (iterator !== null && typeof iterator === "object" && typeof options === "undefined") {
      options = iterator;
      iterator = null;
    }
    const documents = loadDocuments(input, options);
    if (typeof iterator !== "function") return documents;
    for (let index = 0, length = documents.length; index < length; index += 1) iterator(documents[index]);
  }
  function load2(input, options) {
    const documents = loadDocuments(input, options);
    if (documents.length === 0) return;
    else if (documents.length === 1) return documents[0];
    throw new YAMLException2("expected a single document in the stream, but found more");
  }
  module2.exports.loadAll = loadAll2;
  module2.exports.load = load2;
}));
var require_dumper = /* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var common = require_common();
  var YAMLException2 = require_exception();
  var DEFAULT_SCHEMA2 = require_default();
  var _toString = Object.prototype.toString;
  var _hasOwnProperty = Object.prototype.hasOwnProperty;
  var CHAR_BOM = 65279;
  var CHAR_TAB = 9;
  var CHAR_LINE_FEED = 10;
  var CHAR_CARRIAGE_RETURN = 13;
  var CHAR_SPACE = 32;
  var CHAR_EXCLAMATION = 33;
  var CHAR_DOUBLE_QUOTE = 34;
  var CHAR_SHARP = 35;
  var CHAR_PERCENT = 37;
  var CHAR_AMPERSAND = 38;
  var CHAR_SINGLE_QUOTE = 39;
  var CHAR_ASTERISK = 42;
  var CHAR_COMMA = 44;
  var CHAR_MINUS = 45;
  var CHAR_COLON = 58;
  var CHAR_EQUALS = 61;
  var CHAR_GREATER_THAN = 62;
  var CHAR_QUESTION = 63;
  var CHAR_COMMERCIAL_AT = 64;
  var CHAR_LEFT_SQUARE_BRACKET = 91;
  var CHAR_RIGHT_SQUARE_BRACKET = 93;
  var CHAR_GRAVE_ACCENT = 96;
  var CHAR_LEFT_CURLY_BRACKET = 123;
  var CHAR_VERTICAL_LINE = 124;
  var CHAR_RIGHT_CURLY_BRACKET = 125;
  var ESCAPE_SEQUENCES = {};
  ESCAPE_SEQUENCES[0] = "\\0";
  ESCAPE_SEQUENCES[7] = "\\a";
  ESCAPE_SEQUENCES[8] = "\\b";
  ESCAPE_SEQUENCES[9] = "\\t";
  ESCAPE_SEQUENCES[10] = "\\n";
  ESCAPE_SEQUENCES[11] = "\\v";
  ESCAPE_SEQUENCES[12] = "\\f";
  ESCAPE_SEQUENCES[13] = "\\r";
  ESCAPE_SEQUENCES[27] = "\\e";
  ESCAPE_SEQUENCES[34] = '\\"';
  ESCAPE_SEQUENCES[92] = "\\\\";
  ESCAPE_SEQUENCES[133] = "\\N";
  ESCAPE_SEQUENCES[160] = "\\_";
  ESCAPE_SEQUENCES[8232] = "\\L";
  ESCAPE_SEQUENCES[8233] = "\\P";
  var DEPRECATED_BOOLEANS_SYNTAX = [
    "y",
    "Y",
    "yes",
    "Yes",
    "YES",
    "on",
    "On",
    "ON",
    "n",
    "N",
    "no",
    "No",
    "NO",
    "off",
    "Off",
    "OFF"
  ];
  var DEPRECATED_BASE60_SYNTAX = /^[-+]?[0-9_]+(?::[0-9_]+)+(?:\.[0-9_]*)?$/;
  function compileStyleMap(schema, map) {
    if (map === null) return {};
    const result = {};
    const keys = Object.keys(map);
    for (let index = 0, length = keys.length; index < length; index += 1) {
      let tag = keys[index];
      let style = String(map[tag]);
      if (tag.slice(0, 2) === "!!") tag = "tag:yaml.org,2002:" + tag.slice(2);
      const type = schema.compiledTypeMap["fallback"][tag];
      if (type && _hasOwnProperty.call(type.styleAliases, style)) style = type.styleAliases[style];
      result[tag] = style;
    }
    return result;
  }
  function encodeHex(character) {
    let handle;
    let length;
    const string = character.toString(16).toUpperCase();
    if (character <= 255) {
      handle = "x";
      length = 2;
    } else if (character <= 65535) {
      handle = "u";
      length = 4;
    } else if (character <= 4294967295) {
      handle = "U";
      length = 8;
    } else throw new YAMLException2("code point within a string may not be greater than 0xFFFFFFFF");
    return "\\" + handle + common.repeat("0", length - string.length) + string;
  }
  var QUOTING_TYPE_SINGLE = 1;
  var QUOTING_TYPE_DOUBLE = 2;
  function State(options) {
    this.schema = options["schema"] || DEFAULT_SCHEMA2;
    this.indent = Math.max(1, options["indent"] || 2);
    this.noArrayIndent = options["noArrayIndent"] || false;
    this.skipInvalid = options["skipInvalid"] || false;
    this.flowLevel = common.isNothing(options["flowLevel"]) ? -1 : options["flowLevel"];
    this.styleMap = compileStyleMap(this.schema, options["styles"] || null);
    this.sortKeys = options["sortKeys"] || false;
    this.lineWidth = options["lineWidth"] || 80;
    this.noRefs = options["noRefs"] || false;
    this.noCompatMode = options["noCompatMode"] || false;
    this.condenseFlow = options["condenseFlow"] || false;
    this.quotingType = options["quotingType"] === '"' ? QUOTING_TYPE_DOUBLE : QUOTING_TYPE_SINGLE;
    this.forceQuotes = options["forceQuotes"] || false;
    this.replacer = typeof options["replacer"] === "function" ? options["replacer"] : null;
    this.implicitTypes = this.schema.compiledImplicit;
    this.explicitTypes = this.schema.compiledExplicit;
    this.tag = null;
    this.result = "";
    this.duplicates = [];
    this.usedDuplicates = null;
  }
  function indentString(string, spaces) {
    const ind = common.repeat(" ", spaces);
    let position = 0;
    let result = "";
    const length = string.length;
    while (position < length) {
      let line;
      const next = string.indexOf("\n", position);
      if (next === -1) {
        line = string.slice(position);
        position = length;
      } else {
        line = string.slice(position, next + 1);
        position = next + 1;
      }
      if (line.length && line !== "\n") result += ind;
      result += line;
    }
    return result;
  }
  function generateNextLine(state, level) {
    return "\n" + common.repeat(" ", state.indent * level);
  }
  function testImplicitResolving(state, str) {
    for (let index = 0, length = state.implicitTypes.length; index < length; index += 1) if (state.implicitTypes[index].resolve(str)) return true;
    return false;
  }
  function isWhitespace(c) {
    return c === CHAR_SPACE || c === CHAR_TAB;
  }
  function isPrintable(c) {
    return c >= 32 && c <= 126 || c >= 161 && c <= 55295 && c !== 8232 && c !== 8233 || c >= 57344 && c <= 65533 && c !== CHAR_BOM || c >= 65536 && c <= 1114111;
  }
  function isNsCharOrWhitespace(c) {
    return isPrintable(c) && c !== CHAR_BOM && c !== CHAR_CARRIAGE_RETURN && c !== CHAR_LINE_FEED;
  }
  function isPlainSafe(c, prev, inblock) {
    const cIsNsCharOrWhitespace = isNsCharOrWhitespace(c);
    const cIsNsChar = cIsNsCharOrWhitespace && !isWhitespace(c);
    return (inblock ? cIsNsCharOrWhitespace : cIsNsCharOrWhitespace && c !== CHAR_COMMA && c !== CHAR_LEFT_SQUARE_BRACKET && c !== CHAR_RIGHT_SQUARE_BRACKET && c !== CHAR_LEFT_CURLY_BRACKET && c !== CHAR_RIGHT_CURLY_BRACKET) && c !== CHAR_SHARP && !(prev === CHAR_COLON && !cIsNsChar) || isNsCharOrWhitespace(prev) && !isWhitespace(prev) && c === CHAR_SHARP || prev === CHAR_COLON && cIsNsChar;
  }
  function isPlainSafeFirst(c) {
    return isPrintable(c) && c !== CHAR_BOM && !isWhitespace(c) && c !== CHAR_MINUS && c !== CHAR_QUESTION && c !== CHAR_COLON && c !== CHAR_COMMA && c !== CHAR_LEFT_SQUARE_BRACKET && c !== CHAR_RIGHT_SQUARE_BRACKET && c !== CHAR_LEFT_CURLY_BRACKET && c !== CHAR_RIGHT_CURLY_BRACKET && c !== CHAR_SHARP && c !== CHAR_AMPERSAND && c !== CHAR_ASTERISK && c !== CHAR_EXCLAMATION && c !== CHAR_VERTICAL_LINE && c !== CHAR_EQUALS && c !== CHAR_GREATER_THAN && c !== CHAR_SINGLE_QUOTE && c !== CHAR_DOUBLE_QUOTE && c !== CHAR_PERCENT && c !== CHAR_COMMERCIAL_AT && c !== CHAR_GRAVE_ACCENT;
  }
  function isPlainSafeLast(c) {
    return !isWhitespace(c) && c !== CHAR_COLON;
  }
  function codePointAt(string, pos) {
    const first = string.charCodeAt(pos);
    let second;
    if (first >= 55296 && first <= 56319 && pos + 1 < string.length) {
      second = string.charCodeAt(pos + 1);
      if (second >= 56320 && second <= 57343) return (first - 55296) * 1024 + second - 56320 + 65536;
    }
    return first;
  }
  function needIndentIndicator(string) {
    return /^\n* /.test(string);
  }
  var STYLE_PLAIN = 1;
  var STYLE_SINGLE = 2;
  var STYLE_LITERAL = 3;
  var STYLE_FOLDED = 4;
  var STYLE_DOUBLE = 5;
  function chooseScalarStyle(string, singleLineOnly, indentPerLevel, lineWidth, testAmbiguousType, quotingType, forceQuotes, inblock) {
    let i;
    let char = 0;
    let prevChar = null;
    let hasLineBreak = false;
    let hasFoldableLine = false;
    const shouldTrackWidth = lineWidth !== -1;
    let previousLineBreak = -1;
    let plain = isPlainSafeFirst(codePointAt(string, 0)) && isPlainSafeLast(codePointAt(string, string.length - 1));
    if (singleLineOnly || forceQuotes) for (i = 0; i < string.length; char >= 65536 ? i += 2 : i++) {
      char = codePointAt(string, i);
      if (!isPrintable(char)) return STYLE_DOUBLE;
      plain = plain && isPlainSafe(char, prevChar, inblock);
      prevChar = char;
    }
    else {
      for (i = 0; i < string.length; char >= 65536 ? i += 2 : i++) {
        char = codePointAt(string, i);
        if (char === CHAR_LINE_FEED) {
          hasLineBreak = true;
          if (shouldTrackWidth) {
            hasFoldableLine = hasFoldableLine || i - previousLineBreak - 1 > lineWidth && string[previousLineBreak + 1] !== " ";
            previousLineBreak = i;
          }
        } else if (!isPrintable(char)) return STYLE_DOUBLE;
        plain = plain && isPlainSafe(char, prevChar, inblock);
        prevChar = char;
      }
      hasFoldableLine = hasFoldableLine || shouldTrackWidth && i - previousLineBreak - 1 > lineWidth && string[previousLineBreak + 1] !== " ";
    }
    if (!hasLineBreak && !hasFoldableLine) {
      if (plain && !forceQuotes && !testAmbiguousType(string)) return STYLE_PLAIN;
      return quotingType === QUOTING_TYPE_DOUBLE ? STYLE_DOUBLE : STYLE_SINGLE;
    }
    if (indentPerLevel > 9 && needIndentIndicator(string)) return STYLE_DOUBLE;
    if (!forceQuotes) return hasFoldableLine ? STYLE_FOLDED : STYLE_LITERAL;
    return quotingType === QUOTING_TYPE_DOUBLE ? STYLE_DOUBLE : STYLE_SINGLE;
  }
  function writeScalar(state, string, level, iskey, inblock) {
    state.dump = (function() {
      if (string.length === 0) return state.quotingType === QUOTING_TYPE_DOUBLE ? '""' : "''";
      if (!state.noCompatMode) {
        if (DEPRECATED_BOOLEANS_SYNTAX.indexOf(string) !== -1 || DEPRECATED_BASE60_SYNTAX.test(string)) return state.quotingType === QUOTING_TYPE_DOUBLE ? '"' + string + '"' : "'" + string + "'";
      }
      const indent = state.indent * Math.max(1, level);
      const lineWidth = state.lineWidth === -1 ? -1 : Math.max(Math.min(state.lineWidth, 40), state.lineWidth - indent);
      const singleLineOnly = iskey || state.flowLevel > -1 && level >= state.flowLevel;
      function testAmbiguity(string2) {
        return testImplicitResolving(state, string2);
      }
      switch (chooseScalarStyle(string, singleLineOnly, state.indent, lineWidth, testAmbiguity, state.quotingType, state.forceQuotes && !iskey, inblock)) {
        case STYLE_PLAIN:
          return string;
        case STYLE_SINGLE:
          return "'" + string.replace(/'/g, "''") + "'";
        case STYLE_LITERAL:
          return "|" + blockHeader(string, state.indent) + dropEndingNewline(indentString(string, indent));
        case STYLE_FOLDED:
          return ">" + blockHeader(string, state.indent) + dropEndingNewline(indentString(foldString(string, lineWidth), indent));
        case STYLE_DOUBLE:
          return '"' + escapeString(string, lineWidth) + '"';
        default:
          throw new YAMLException2("impossible error: invalid scalar style");
      }
    })();
  }
  function blockHeader(string, indentPerLevel) {
    const indentIndicator = needIndentIndicator(string) ? String(indentPerLevel) : "";
    const clip = string[string.length - 1] === "\n";
    return indentIndicator + (clip && (string[string.length - 2] === "\n" || string === "\n") ? "+" : clip ? "" : "-") + "\n";
  }
  function dropEndingNewline(string) {
    return string[string.length - 1] === "\n" ? string.slice(0, -1) : string;
  }
  function foldString(string, width) {
    const lineRe = /(\n+)([^\n]*)/g;
    let result = (function() {
      let nextLF = string.indexOf("\n");
      nextLF = nextLF !== -1 ? nextLF : string.length;
      lineRe.lastIndex = nextLF;
      return foldLine(string.slice(0, nextLF), width);
    })();
    let prevMoreIndented = string[0] === "\n" || string[0] === " ";
    let moreIndented;
    let match;
    while (match = lineRe.exec(string)) {
      const prefix = match[1];
      const line = match[2];
      moreIndented = line[0] === " ";
      result += prefix + (!prevMoreIndented && !moreIndented && line !== "" ? "\n" : "") + foldLine(line, width);
      prevMoreIndented = moreIndented;
    }
    return result;
  }
  function foldLine(line, width) {
    if (line === "" || line[0] === " ") return line;
    const breakRe = / [^ ]/g;
    let match;
    let start = 0;
    let end;
    let curr = 0;
    let next = 0;
    let result = "";
    while (match = breakRe.exec(line)) {
      next = match.index;
      if (next - start > width) {
        end = curr > start ? curr : next;
        result += "\n" + line.slice(start, end);
        start = end + 1;
      }
      curr = next;
    }
    result += "\n";
    if (line.length - start > width && curr > start) result += line.slice(start, curr) + "\n" + line.slice(curr + 1);
    else result += line.slice(start);
    return result.slice(1);
  }
  function escapeString(string) {
    let result = "";
    let char = 0;
    for (let i = 0; i < string.length; char >= 65536 ? i += 2 : i++) {
      char = codePointAt(string, i);
      const escapeSeq = ESCAPE_SEQUENCES[char];
      if (!escapeSeq && isPrintable(char)) {
        result += string[i];
        if (char >= 65536) result += string[i + 1];
      } else result += escapeSeq || encodeHex(char);
    }
    return result;
  }
  function writeFlowSequence(state, level, object) {
    let _result = "";
    const _tag = state.tag;
    for (let index = 0, length = object.length; index < length; index += 1) {
      let value = object[index];
      if (state.replacer) value = state.replacer.call(object, String(index), value);
      if (writeNode(state, level, value, false, false) || typeof value === "undefined" && writeNode(state, level, null, false, false)) {
        if (_result !== "") _result += "," + (!state.condenseFlow ? " " : "");
        _result += state.dump;
      }
    }
    state.tag = _tag;
    state.dump = "[" + _result + "]";
  }
  function writeBlockSequence(state, level, object, compact) {
    let _result = "";
    const _tag = state.tag;
    for (let index = 0, length = object.length; index < length; index += 1) {
      let value = object[index];
      if (state.replacer) value = state.replacer.call(object, String(index), value);
      if (writeNode(state, level + 1, value, true, true, false, true) || typeof value === "undefined" && writeNode(state, level + 1, null, true, true, false, true)) {
        if (!compact || _result !== "") _result += generateNextLine(state, level);
        if (state.dump && CHAR_LINE_FEED === state.dump.charCodeAt(0)) _result += "-";
        else _result += "- ";
        _result += state.dump;
      }
    }
    state.tag = _tag;
    state.dump = _result || "[]";
  }
  function writeFlowMapping(state, level, object) {
    let _result = "";
    const _tag = state.tag;
    const objectKeyList = Object.keys(object);
    for (let index = 0, length = objectKeyList.length; index < length; index += 1) {
      let pairBuffer = "";
      if (_result !== "") pairBuffer += ", ";
      if (state.condenseFlow) pairBuffer += '"';
      const objectKey = objectKeyList[index];
      let objectValue = object[objectKey];
      if (state.replacer) objectValue = state.replacer.call(object, objectKey, objectValue);
      if (!writeNode(state, level, objectKey, false, false)) continue;
      if (state.dump.length > 1024) pairBuffer += "? ";
      pairBuffer += state.dump + (state.condenseFlow ? '"' : "") + ":" + (state.condenseFlow ? "" : " ");
      if (!writeNode(state, level, objectValue, false, false)) continue;
      pairBuffer += state.dump;
      _result += pairBuffer;
    }
    state.tag = _tag;
    state.dump = "{" + _result + "}";
  }
  function writeBlockMapping(state, level, object, compact) {
    let _result = "";
    const _tag = state.tag;
    const objectKeyList = Object.keys(object);
    if (state.sortKeys === true) objectKeyList.sort();
    else if (typeof state.sortKeys === "function") objectKeyList.sort(state.sortKeys);
    else if (state.sortKeys) throw new YAMLException2("sortKeys must be a boolean or a function");
    for (let index = 0, length = objectKeyList.length; index < length; index += 1) {
      let pairBuffer = "";
      if (!compact || _result !== "") pairBuffer += generateNextLine(state, level);
      const objectKey = objectKeyList[index];
      let objectValue = object[objectKey];
      if (state.replacer) objectValue = state.replacer.call(object, objectKey, objectValue);
      if (!writeNode(state, level + 1, objectKey, true, true, true)) continue;
      const explicitPair = state.tag !== null && state.tag !== "?" || state.dump && state.dump.length > 1024;
      if (explicitPair) if (state.dump && CHAR_LINE_FEED === state.dump.charCodeAt(0)) pairBuffer += "?";
      else pairBuffer += "? ";
      pairBuffer += state.dump;
      if (explicitPair) pairBuffer += generateNextLine(state, level);
      if (!writeNode(state, level + 1, objectValue, true, explicitPair)) continue;
      if (state.dump && CHAR_LINE_FEED === state.dump.charCodeAt(0)) pairBuffer += ":";
      else pairBuffer += ": ";
      pairBuffer += state.dump;
      _result += pairBuffer;
    }
    state.tag = _tag;
    state.dump = _result || "{}";
  }
  function detectType(state, object, explicit) {
    const typeList = explicit ? state.explicitTypes : state.implicitTypes;
    for (let index = 0, length = typeList.length; index < length; index += 1) {
      const type = typeList[index];
      if ((type.instanceOf || type.predicate) && (!type.instanceOf || typeof object === "object" && object instanceof type.instanceOf) && (!type.predicate || type.predicate(object))) {
        if (explicit) if (type.multi && type.representName) state.tag = type.representName(object);
        else state.tag = type.tag;
        else state.tag = "?";
        if (type.represent) {
          const style = state.styleMap[type.tag] || type.defaultStyle;
          let _result;
          if (_toString.call(type.represent) === "[object Function]") _result = type.represent(object, style);
          else if (_hasOwnProperty.call(type.represent, style)) _result = type.represent[style](object, style);
          else throw new YAMLException2("!<" + type.tag + '> tag resolver accepts not "' + style + '" style');
          state.dump = _result;
        }
        return true;
      }
    }
    return false;
  }
  function writeNode(state, level, object, block, compact, iskey, isblockseq) {
    state.tag = null;
    state.dump = object;
    if (!detectType(state, object, false)) detectType(state, object, true);
    const type = _toString.call(state.dump);
    const inblock = block;
    if (block) block = state.flowLevel < 0 || state.flowLevel > level;
    const objectOrArray = type === "[object Object]" || type === "[object Array]";
    let duplicateIndex;
    let duplicate;
    if (objectOrArray) {
      duplicateIndex = state.duplicates.indexOf(object);
      duplicate = duplicateIndex !== -1;
    }
    if (state.tag !== null && state.tag !== "?" || duplicate || state.indent !== 2 && level > 0) compact = false;
    if (duplicate && state.usedDuplicates[duplicateIndex]) state.dump = "*ref_" + duplicateIndex;
    else {
      if (objectOrArray && duplicate && !state.usedDuplicates[duplicateIndex]) state.usedDuplicates[duplicateIndex] = true;
      if (type === "[object Object]") if (block && Object.keys(state.dump).length !== 0) {
        writeBlockMapping(state, level, state.dump, compact);
        if (duplicate) state.dump = "&ref_" + duplicateIndex + state.dump;
      } else {
        writeFlowMapping(state, level, state.dump);
        if (duplicate) state.dump = "&ref_" + duplicateIndex + " " + state.dump;
      }
      else if (type === "[object Array]") if (block && state.dump.length !== 0) {
        if (state.noArrayIndent && !isblockseq && level > 0) writeBlockSequence(state, level - 1, state.dump, compact);
        else writeBlockSequence(state, level, state.dump, compact);
        if (duplicate) state.dump = "&ref_" + duplicateIndex + state.dump;
      } else {
        writeFlowSequence(state, level, state.dump);
        if (duplicate) state.dump = "&ref_" + duplicateIndex + " " + state.dump;
      }
      else if (type === "[object String]") {
        if (state.tag !== "?") writeScalar(state, state.dump, level, iskey, inblock);
      } else if (type === "[object Undefined]") return false;
      else {
        if (state.skipInvalid) return false;
        throw new YAMLException2("unacceptable kind of an object to dump " + type);
      }
      if (state.tag !== null && state.tag !== "?") {
        let tagStr = encodeURI(state.tag[0] === "!" ? state.tag.slice(1) : state.tag).replace(/!/g, "%21");
        if (state.tag[0] === "!") tagStr = "!" + tagStr;
        else if (tagStr.slice(0, 18) === "tag:yaml.org,2002:") tagStr = "!!" + tagStr.slice(18);
        else tagStr = "!<" + tagStr + ">";
        state.dump = tagStr + " " + state.dump;
      }
    }
    return true;
  }
  function getDuplicateReferences(object, state) {
    const objects = [];
    const duplicatesIndexes = [];
    inspectNode(object, objects, duplicatesIndexes);
    const length = duplicatesIndexes.length;
    for (let index = 0; index < length; index += 1) state.duplicates.push(objects[duplicatesIndexes[index]]);
    state.usedDuplicates = new Array(length);
  }
  function inspectNode(object, objects, duplicatesIndexes) {
    if (object !== null && typeof object === "object") {
      const index = objects.indexOf(object);
      if (index !== -1) {
        if (duplicatesIndexes.indexOf(index) === -1) duplicatesIndexes.push(index);
      } else {
        objects.push(object);
        if (Array.isArray(object)) for (let i = 0, length = object.length; i < length; i += 1) inspectNode(object[i], objects, duplicatesIndexes);
        else {
          const objectKeyList = Object.keys(object);
          for (let i = 0, length = objectKeyList.length; i < length; i += 1) inspectNode(object[objectKeyList[i]], objects, duplicatesIndexes);
        }
      }
    }
  }
  function dump2(input, options) {
    options = options || {};
    const state = new State(options);
    if (!state.noRefs) getDuplicateReferences(input, state);
    let value = input;
    if (state.replacer) value = state.replacer.call({ "": value }, "", value);
    if (writeNode(state, 0, value, true, true)) return state.dump + "\n";
    return "";
  }
  module2.exports.dump = dump2;
}));
var import_js_yaml = /* @__PURE__ */ __toESM((/* @__PURE__ */ __commonJSMin(((exports, module2) => {
  var loader = require_loader();
  var dumper = require_dumper();
  function renamed(from, to) {
    return function() {
      throw new Error("Function yaml." + from + " is removed in js-yaml 4. Use yaml." + to + " instead, which is now safe by default.");
    };
  }
  module2.exports.Type = require_type();
  module2.exports.Schema = require_schema();
  module2.exports.FAILSAFE_SCHEMA = require_failsafe();
  module2.exports.JSON_SCHEMA = require_json();
  module2.exports.CORE_SCHEMA = require_core();
  module2.exports.DEFAULT_SCHEMA = require_default();
  module2.exports.load = loader.load;
  module2.exports.loadAll = loader.loadAll;
  module2.exports.dump = dumper.dump;
  module2.exports.YAMLException = require_exception();
  module2.exports.types = {
    binary: require_binary(),
    float: require_float(),
    map: require_map(),
    null: require_null(),
    pairs: require_pairs(),
    set: require_set(),
    timestamp: require_timestamp(),
    bool: require_bool(),
    int: require_int(),
    merge: require_merge(),
    omap: require_omap(),
    seq: require_seq(),
    str: require_str()
  };
  module2.exports.safeLoad = renamed("safeLoad", "load");
  module2.exports.safeLoadAll = renamed("safeLoadAll", "loadAll");
  module2.exports.safeDump = renamed("safeDump", "dump");
})))(), 1);
var { Type, Schema, FAILSAFE_SCHEMA, JSON_SCHEMA, CORE_SCHEMA, DEFAULT_SCHEMA, load, loadAll, dump, YAMLException, types, safeLoad, safeLoadAll, safeDump } = import_js_yaml.default;
var index_vite_proxy_tmp_default = import_js_yaml.default;

// src/utils/frontmatter.ts
function extractFrontmatter(markdownContent) {
  const content = markdownContent.replace(/\r\n/g, "\n");
  const lines = content.split("\n");
  let startIndex = -1;
  for (let i = 0; i < lines.length; i++) {
    const trimmed = lines[i].trim();
    if (trimmed.length === 0) continue;
    if (trimmed === "---") {
      startIndex = i;
      break;
    } else {
      return null;
    }
  }
  if (startIndex === -1) return null;
  let endIndex = -1;
  for (let i = startIndex + 1; i < lines.length; i++) {
    if (lines[i].trim() === "---") {
      endIndex = i;
      break;
    }
  }
  if (endIndex === -1) return null;
  const yamlLines = lines.slice(startIndex + 1, endIndex);
  return yamlLines.join("\n");
}
function parseFrontmatter(markdownContent) {
  const yamlContent = extractFrontmatter(markdownContent);
  if (!yamlContent) return {};
  try {
    const parsed = load(yamlContent);
    return parsed || {};
  } catch (error) {
    console.error("Failed to parse frontmatter:", error);
    return {};
  }
}
function extractSceneBody(markdownContent) {
  const content = markdownContent.replace(/\r\n/g, "\n");
  const lines = content.split("\n");
  let endIndex = -1;
  let inFrontmatter = false;
  for (let i = 0; i < lines.length; i++) {
    const trimmed = lines[i].trim();
    if (i === 0 && trimmed === "---") {
      inFrontmatter = true;
      continue;
    }
    if (inFrontmatter && trimmed === "---") {
      endIndex = i;
      break;
    }
  }
  if (endIndex === -1) return content;
  return lines.slice(endIndex + 1).join("\n");
}

// src/cm6/sidebar-view.ts
var import_obsidian = require("obsidian");
var VIEW_TYPE_VN_DSL = "vn-dsl-sidebar";
var VNDslSidebarView = class extends import_obsidian.ItemView {
  constructor(leaf, plugin) {
    super(leaf);
    this.updateId = 0;
    this.shouldScrollToBottom = false;
    // Состояния редактирования
    this.isEditingVariables = false;
    this.editedVariables = [];
    this.isEditingCharacters = false;
    this.editedCharacters = [];
    this.isEditingCommands = false;
    this.editedCommands = [];
    this.plugin = plugin;
  }
  getViewType() {
    return VIEW_TYPE_VN_DSL;
  }
  getDisplayText() {
    return "VN-DSL \u041F\u0430\u043D\u0435\u043B\u044C";
  }
  getIcon() {
    return "list";
  }
  async onOpen() {
    await this.updateView();
    this.registerEvent(
      this.app.workspace.on("active-leaf-change", () => this.updateView())
    );
    this.registerEvent(
      this.app.vault.on("modify", () => this.updateView())
    );
  }
  async onClose() {
  }
  async updateView() {
    const currentId = ++this.updateId;
    const activeFile = this.app.workspace.getActiveFile();
    const registries = this.plugin.getRegistryManager().getRegistries();
    let content = "";
    let diags = [];
    const isScene = activeFile && this.plugin.isSceneFile(activeFile);
    const isEditingAny = this.isEditingVariables || this.isEditingCharacters || this.isEditingCommands;
    if (!isEditingAny && isScene && activeFile) {
      try {
        content = await this.app.vault.read(activeFile);
        diags = this.plugin.getLinter().lint(content, activeFile.basename);
      } catch (e) {
        console.error("[VN-DSL] \u041E\u0448\u0438\u0431\u043A\u0430 \u0447\u0442\u0435\u043D\u0438\u044F \u0430\u043A\u0442\u0438\u0432\u043D\u043E\u0433\u043E \u0444\u0430\u0439\u043B\u0430:", e);
      }
    }
    if (currentId !== this.updateId) {
      return;
    }
    const container = this.contentEl;
    container.empty();
    container.addClass("vn-dsl-sidebar-container");
    const scrollableContent = container.createDiv({ cls: "vn-dsl-sidebar-content" });
    scrollableContent.createEl("h3", { text: "VN-DSL \u0414\u0432\u0438\u0436\u043E\u043A", cls: "vn-dsl-sidebar-title" });
    if (this.isEditingCharacters) {
      const editSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
      const editHeader = editSection.createDiv({ cls: "vn-dsl-edit-header-row" });
      editHeader.createEl("h4", { text: "\u041F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0438" });
      const sortBtn = editHeader.createEl("button", { text: "\u0421\u043E\u0440\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0410-\u042F", cls: "vn-dsl-btn-sort" });
      sortBtn.addEventListener("mousedown", () => {
        this.editedCharacters.sort((a, b) => a.localeCompare(b, "ru"));
        this.updateView();
      });
      const listContainer = editSection.createDiv({ cls: "vn-dsl-edit-list-container" });
      this.editedCharacters.forEach((char, index) => {
        const row = listContainer.createDiv({ cls: "vn-dsl-edit-char-row" });
        const moveGroup = row.createDiv({ cls: "vn-dsl-move-group" });
        const upBtn = moveGroup.createEl("button", { text: "\u25B2", cls: "vn-dsl-btn-move" });
        upBtn.disabled = index === 0;
        upBtn.addEventListener("mousedown", () => {
          const temp = this.editedCharacters[index];
          this.editedCharacters[index] = this.editedCharacters[index - 1];
          this.editedCharacters[index - 1] = temp;
          this.updateView();
        });
        const downBtn = moveGroup.createEl("button", { text: "\u25BC", cls: "vn-dsl-btn-move" });
        downBtn.disabled = index === this.editedCharacters.length - 1;
        downBtn.addEventListener("mousedown", () => {
          const temp = this.editedCharacters[index];
          this.editedCharacters[index] = this.editedCharacters[index + 1];
          this.editedCharacters[index + 1] = temp;
          this.updateView();
        });
        const nameInput = row.createEl("input", {
          type: "text",
          value: char,
          placeholder: "\u0418\u043C\u044F \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0430"
        });
        nameInput.addEventListener("input", (e) => {
          this.editedCharacters[index] = e.target.value;
        });
        const delBtn = row.createEl("button", { text: "\xD7", cls: "vn-dsl-btn-danger" });
        delBtn.addEventListener("mousedown", () => {
          this.editedCharacters.splice(index, 1);
          this.updateView();
        });
      });
      const addBtn = editSection.createEl("button", { text: "\u0414\u043E\u0431\u0430\u0432\u0438\u0442\u044C \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0430", cls: "vn-dsl-btn-primary" });
      addBtn.addEventListener("mousedown", () => {
        this.editedCharacters.push("\u041D\u043E\u0432\u044B\u0439\u041F\u0435\u0440\u0441\u043E\u043D\u0430\u0436");
        this.shouldScrollToBottom = true;
        this.updateView();
      });
      const ctrlBar = editSection.createDiv({ cls: "vn-dsl-ctrl-bar" });
      const saveBtn = ctrlBar.createEl("button", { text: "\u0421\u043E\u0445\u0440\u0430\u043D\u0438\u0442\u044C", cls: "vn-dsl-btn-success" });
      saveBtn.addEventListener("mousedown", async () => {
        const invalid = this.editedCharacters.some((c) => !c.trim());
        if (invalid) {
          new import_obsidian.Notice("\u274C \u041E\u0448\u0438\u0431\u043A\u0430: \u0418\u043C\u0435\u043D\u0430 \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0435\u0439 \u043D\u0435 \u043C\u043E\u0433\u0443\u0442 \u0431\u044B\u0442\u044C \u043F\u0443\u0441\u0442\u044B\u043C\u0438");
          return;
        }
        await this.saveCharactersToConfig();
        this.isEditingCharacters = false;
        await this.updateView();
        new import_obsidian.Notice("\u2705 \u041F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0438 \u0443\u0441\u043F\u0435\u0448\u043D\u043E \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u044B!");
      });
      const cancelBtn = ctrlBar.createEl("button", { text: "\u041E\u0442\u043C\u0435\u043D\u0430", cls: "vn-dsl-btn-danger-alt" });
      cancelBtn.addEventListener("mousedown", () => {
        this.isEditingCharacters = false;
        this.updateView();
      });
      this.triggerScrollIfNeeded(scrollableContent);
      return;
    }
    if (this.isEditingCommands) {
      const editSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
      const editHeader = editSection.createDiv({ cls: "vn-dsl-edit-header-row" });
      editHeader.createEl("h4", { text: "\u041A\u043E\u043C\u0430\u043D\u0434\u044B" });
      const sortBtn = editHeader.createEl("button", { text: "\u0421\u043E\u0440\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0410-\u042F", cls: "vn-dsl-btn-sort" });
      sortBtn.addEventListener("mousedown", () => {
        this.editedCommands.sort((a, b) => a.name.localeCompare(b.name, "ru"));
        this.updateView();
      });
      const listContainer = editSection.createDiv({ cls: "vn-dsl-edit-list-container" });
      this.editedCommands.forEach((cmd, index) => {
        const block = listContainer.createDiv({ cls: "vn-dsl-edit-cmd-block" });
        const firstRow = block.createDiv({ cls: "vn-dsl-edit-cmd-row" });
        const moveGroup = block.createDiv({ cls: "vn-dsl-move-group" });
        const upBtn = moveGroup.createEl("button", { text: "\u25B2", cls: "vn-dsl-btn-move" });
        upBtn.disabled = index === 0;
        upBtn.addEventListener("mousedown", () => {
          const temp = this.editedCommands[index];
          this.editedCommands[index] = this.editedCommands[index - 1];
          this.editedCommands[index - 1] = temp;
          this.updateView();
        });
        const downBtn = moveGroup.createEl("button", { text: "\u25BC", cls: "vn-dsl-btn-move" });
        downBtn.disabled = index === this.editedCommands.length - 1;
        downBtn.addEventListener("mousedown", () => {
          const temp = this.editedCommands[index];
          this.editedCommands[index] = this.editedCommands[index + 1];
          this.editedCommands[index + 1] = temp;
          this.updateView();
        });
        const nameInput = firstRow.createEl("input", {
          type: "text",
          value: cmd.name,
          placeholder: "\u0418\u043C\u044F\u041A\u043E\u043C\u0430\u043D\u0434\u044B"
        });
        nameInput.addEventListener("input", (e) => {
          cmd.name = e.target.value;
        });
        const catSelect = firstRow.createEl("select");
        const categories = ["builtin", "user"];
        categories.forEach((cat) => {
          const opt = catSelect.createEl("option", { value: cat, text: cat });
          opt.selected = cmd.category === cat;
        });
        catSelect.addEventListener("change", (e) => {
          cmd.category = e.target.value;
        });
        const delBtn = firstRow.createEl("button", { text: "\xD7", cls: "vn-dsl-btn-danger" });
        delBtn.addEventListener("mousedown", () => {
          this.editedCommands.splice(index, 1);
          this.updateView();
        });
        const descRow = block.createDiv({ cls: "vn-dsl-edit-cmd-row" });
        const descInput = descRow.createEl("input", {
          type: "text",
          value: cmd.description,
          placeholder: "\u041A\u0440\u0430\u0442\u043A\u043E\u0435 \u043E\u043F\u0438\u0441\u0430\u043D\u0438\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u044B"
        });
        descInput.addEventListener("input", (e) => {
          cmd.description = e.target.value;
        });
        const argsRow = block.createDiv({ cls: "vn-dsl-edit-cmd-row" });
        const argsInput = argsRow.createEl("input", {
          type: "text",
          value: cmd.argsStr,
          placeholder: "\u0430\u0440\u04331:\u0442\u0438\u043F, \u0430\u0440\u04332:\u0442\u0438\u043F?, \u0430\u0440\u04333:\u0442\u0438\u043F..."
        });
        argsInput.addEventListener("input", (e) => {
          cmd.argsStr = e.target.value;
        });
      });
      const addBtn = editSection.createEl("button", { text: "\u0414\u043E\u0431\u0430\u0432\u0438\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443", cls: "vn-dsl-btn-primary" });
      addBtn.addEventListener("mousedown", () => {
        this.editedCommands.push({ name: "\u041D\u043E\u0432\u0430\u044F\u041A\u043E\u043C\u0430\u043D\u0434\u0430", description: "\u041E\u043F\u0438\u0441\u0430\u043D\u0438\u0435", category: "user", argsStr: "" });
        this.shouldScrollToBottom = true;
        this.updateView();
      });
      const ctrlBar = editSection.createDiv({ cls: "vn-dsl-ctrl-bar" });
      const saveBtn = ctrlBar.createEl("button", { text: "\u0421\u043E\u0445\u0440\u0430\u043D\u0438\u0442\u044C", cls: "vn-dsl-btn-success" });
      saveBtn.addEventListener("mousedown", async () => {
        const invalid = this.editedCommands.some((c) => !c.name.trim());
        if (invalid) {
          new import_obsidian.Notice("\u274C \u041E\u0448\u0438\u0431\u043A\u0430: \u0418\u043C\u0435\u043D\u0430 \u043A\u043E\u043C\u0430\u043D\u0434 \u043D\u0435 \u043C\u043E\u0433\u0443\u0442 \u0431\u044B\u0442\u044C \u043F\u0443\u0441\u0442\u044B\u043C\u0438");
          return;
        }
        await this.saveCommandsToConfig();
        this.isEditingCommands = false;
        await this.updateView();
        new import_obsidian.Notice("\u2705 \u041A\u043E\u043C\u0430\u043D\u0434\u044B \u0438 \u0441\u0438\u0433\u043D\u0430\u0442\u0443\u0440\u044B \u0443\u0441\u043F\u0435\u0448\u043D\u043E \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u044B!");
      });
      const cancelBtn = ctrlBar.createEl("button", { text: "\u041E\u0442\u043C\u0435\u043D\u0430", cls: "vn-dsl-btn-danger-alt" });
      cancelBtn.addEventListener("mousedown", () => {
        this.isEditingCommands = false;
        this.updateView();
      });
      this.triggerScrollIfNeeded(scrollableContent);
      return;
    }
    if (this.isEditingVariables) {
      const editSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
      const editHeader = editSection.createDiv({ cls: "vn-dsl-edit-header-row" });
      editHeader.createEl("h4", { text: "\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0435" });
      const sortBtn = editHeader.createEl("button", { text: "\u0421\u043E\u0440\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0410-\u042F", cls: "vn-dsl-btn-sort" });
      sortBtn.addEventListener("mousedown", () => {
        this.editedVariables.sort((a, b) => {
          const aName = a.name.trim();
          const bName = b.name.trim();
          const aIsGlobal = aName.toLowerCase().startsWith("\u0433\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439");
          const bIsGlobal = bName.toLowerCase().startsWith("\u0433\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439");
          if (aIsGlobal && !bIsGlobal) return -1;
          if (!aIsGlobal && bIsGlobal) return 1;
          return aName.localeCompare(bName, "ru");
        });
        this.updateView();
      });
      const listContainer = editSection.createDiv({ cls: "vn-dsl-edit-list-container" });
      this.editedVariables.forEach((v, index) => {
        const row = listContainer.createDiv({ cls: "vn-dsl-edit-row" });
        const moveGroup = row.createDiv({ cls: "vn-dsl-move-group" });
        const upBtn = moveGroup.createEl("button", { text: "\u25B2", cls: "vn-dsl-btn-move" });
        upBtn.disabled = index === 0;
        upBtn.addEventListener("mousedown", () => {
          const temp = this.editedVariables[index];
          this.editedVariables[index] = this.editedVariables[index - 1];
          this.editedVariables[index - 1] = temp;
          this.updateView();
        });
        const downBtn = moveGroup.createEl("button", { text: "\u25BC", cls: "vn-dsl-btn-move" });
        downBtn.disabled = index === this.editedVariables.length - 1;
        downBtn.addEventListener("mousedown", () => {
          const temp = this.editedVariables[index];
          this.editedVariables[index] = this.editedVariables[index + 1];
          this.editedVariables[index + 1] = temp;
          this.updateView();
        });
        const nameInput = row.createEl("input", {
          type: "text",
          value: v.name,
          placeholder: "\u0413\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439.\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0430\u044F"
        });
        nameInput.addEventListener("input", (e) => {
          v.name = e.target.value;
        });
        const typeSelect = row.createEl("select");
        const types2 = ["var", "int", "float", "string", "bool", "enum"];
        types2.forEach((t) => {
          const opt = typeSelect.createEl("option", { value: t, text: t });
          opt.selected = v.type === t;
        });
        typeSelect.addEventListener("change", (e) => {
          v.type = e.target.value;
          this.updateView();
        });
        const delBtn = row.createEl("button", { text: "\xD7", cls: "vn-dsl-btn-danger" });
        delBtn.addEventListener("mousedown", () => {
          this.editedVariables.splice(index, 1);
          this.updateView();
        });
        if (v.type === "enum") {
          const enumInput = row.createEl("input", {
            type: "text",
            value: v.enumValuesStr,
            placeholder: "\u0417\u043D\u0430\u0447\u0435\u043D\u0438\u04351, \u0417\u043D\u0430\u0447\u0435\u043D\u0438\u04352, \u0417\u043D\u0430\u0447\u0435\u043D\u0438\u04353",
            cls: "vn-dsl-enum-input"
          });
          enumInput.addEventListener("input", (e) => {
            v.enumValuesStr = e.target.value;
          });
        }
      });
      const addBtn = editSection.createEl("button", { text: "\u0414\u043E\u0431\u0430\u0432\u0438\u0442\u044C \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0443\u044E", cls: "vn-dsl-btn-primary" });
      addBtn.addEventListener("mousedown", () => {
        this.editedVariables.push({ name: "\u0413\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439.\u041D\u043E\u0432\u0430\u044F\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u0430\u044F", type: "var", enumValuesStr: "" });
        this.shouldScrollToBottom = true;
        this.updateView();
      });
      const ctrlBar = editSection.createDiv({ cls: "vn-dsl-ctrl-bar" });
      const saveBtn = ctrlBar.createEl("button", { text: "\u0421\u043E\u0445\u0440\u0430\u043D\u0438\u0442\u044C", cls: "vn-dsl-btn-success" });
      saveBtn.addEventListener("mousedown", async () => {
        const invalid = this.editedVariables.some((v) => !v.name.trim() || !v.name.includes(".") && !v.name.includes(":"));
        if (invalid) {
          new import_obsidian.Notice("\u274C \u041E\u0448\u0438\u0431\u043A\u0430: \u0418\u043C\u044F \u0434\u043E\u043B\u0436\u043D\u043E \u0431\u044B\u0442\u044C \u0437\u0430\u043F\u043E\u043B\u043D\u0435\u043D\u043E \u0438 \u0441\u043E\u0434\u0435\u0440\u0436\u0430\u0442\u044C \u0440\u0430\u0437\u0434\u0435\u043B\u0438\u0442\u0435\u043B\u044C (\u043D\u0430\u043F\u0440\u0438\u043C\u0435\u0440, \u0413\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439.\u0414\u0435\u043D\u044C\u0433\u0438)");
          return;
        }
        await this.saveVariablesToConfig();
        this.isEditingVariables = false;
        await this.updateView();
        new import_obsidian.Notice("\u2705 \u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0435 \u0443\u0441\u043F\u0435\u0448\u043D\u043E \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u044B!");
      });
      const cancelBtn = ctrlBar.createEl("button", { text: "\u041E\u0442\u043C\u0435\u043D\u0430", cls: "vn-dsl-btn-danger-alt" });
      cancelBtn.addEventListener("mousedown", () => {
        this.isEditingVariables = false;
        this.updateView();
      });
      this.triggerScrollIfNeeded(scrollableContent);
      return;
    }
    const diagSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
    diagSection.createEl("h4", { text: "\u041E\u0448\u0438\u0431\u043A\u0438 \u0442\u0435\u043A\u0443\u0449\u0435\u0439 \u0441\u0446\u0435\u043D\u044B" });
    if (isScene && activeFile) {
      if (diags.length === 0) {
        diagSection.createEl("p", { text: "\u041E\u0448\u0438\u0431\u043E\u043A \u0432 \u0441\u0446\u0435\u043D\u0435 \u043D\u0435\u0442", cls: "vn-dsl-success-msg" });
      } else {
        const list = diagSection.createEl("ul", { cls: "vn-dsl-error-list" });
        for (const diag of diags) {
          const item = list.createEl("li", {
            text: `\u0421\u0442\u0440\u043E\u043A\u0430 ${diag.line}: ${diag.message}`,
            cls: diag.severity === "error" ? "vn-dsl-err-item" : "vn-dsl-warn-item"
          });
          item.addEventListener("mousedown", () => {
            const activeLeaf = this.app.workspace.getMostRecentLeaf();
            if (activeLeaf) {
              const editor = activeLeaf.view.editor;
              if (editor) {
                editor.setCursor({ line: diag.line - 1, ch: 0 });
                editor.scrollIntoView({ from: { line: diag.line - 1, ch: 0 }, to: { line: diag.line - 1, ch: 0 } }, true);
                editor.focus();
              }
            }
          });
        }
      }
    } else {
      diagSection.createEl("p", {
        text: "\u0410\u043A\u0442\u0438\u0432\u043D\u044B\u0439 \u0444\u0430\u0439\u043B \u043D\u0435 \u044F\u0432\u043B\u044F\u0435\u0442\u0441\u044F \u0441\u0446\u0435\u043D\u043E\u0439 (\u043E\u0442\u0441\u0443\u0442\u0441\u0442\u0432\u0443\u0435\u0442 scene_id \u0432\u043E frontmatter)",
        cls: "vn-dsl-muted-text"
      });
    }
    const charsSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
    const charsHeader = charsSection.createDiv({ cls: "vn-dsl-sidebar-section-header" });
    charsHeader.createEl("h4", { text: "\u041F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0438 \u043F\u0440\u043E\u0435\u043A\u0442\u0430" });
    const editCharsBtn = charsHeader.createEl("button", { text: "\u0420\u0435\u0434\u0430\u043A\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C", cls: "vn-dsl-btn-edit" });
    editCharsBtn.addEventListener("mousedown", () => {
      this.isEditingCharacters = true;
      this.editedCharacters = Array.from(registries.characters);
      this.updateView();
    });
    if (registries.characters.size === 0) {
      charsSection.createEl("p", { text: "\u041F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0438 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u044B", cls: "vn-dsl-muted-text" });
    } else {
      const tagsContainer = charsSection.createDiv({ cls: "vn-dsl-tag-container" });
      for (const char of registries.characters) {
        tagsContainer.createEl("span", { text: char, cls: "vn-dsl-char-tag" });
      }
    }
    const varsSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
    const varsHeader = varsSection.createDiv({ cls: "vn-dsl-sidebar-section-header" });
    varsHeader.createEl("h4", { text: "\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0435 \u043F\u0440\u043E\u0435\u043A\u0442\u0430" });
    const editBtn = varsHeader.createEl("button", { text: "\u0420\u0435\u0434\u0430\u043A\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C", cls: "vn-dsl-btn-edit" });
    editBtn.addEventListener("mousedown", () => {
      this.isEditingVariables = true;
      this.editedVariables = Array.from(registries.variables.entries()).map(([name, def]) => {
        let type = "var";
        let enumValuesStr = "";
        if (typeof def.type === "object" && def.type.type === "enum") {
          type = "enum";
          enumValuesStr = def.type.values.join(", ");
        } else {
          type = def.type;
        }
        return { name, type, enumValuesStr };
      });
      this.updateView();
    });
    if (registries.variables.size === 0) {
      varsSection.createEl("p", { text: "\u041F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0435 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u044B", cls: "vn-dsl-muted-text" });
    } else {
      const varsList = varsSection.createEl("ul", { cls: "vn-dsl-sidebar-list" });
      for (const [name, def] of registries.variables.entries()) {
        const typeStr = typeof def.type === "object" ? `enum: [${def.type.values.join(", ")}]` : def.type;
        const li = varsList.createEl("li", { text: `${name} (${typeStr})` });
        li.title = "\u041D\u0430\u0436\u043C\u0438\u0442\u0435, \u0447\u0442\u043E\u0431\u044B \u0441\u043A\u043E\u043F\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0438\u043C\u044F \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u043E\u0439";
        li.addEventListener("mousedown", async (e) => {
          e.stopPropagation();
          try {
            await navigator.clipboard.writeText(name);
            new import_obsidian.Notice(`\u0421\u043A\u043E\u043F\u0438\u0440\u043E\u0432\u0430\u043D\u043E: ${name}`);
          } catch (err) {
            console.error("\u041D\u0435 \u0443\u0434\u0430\u043B\u043E\u0441\u044C \u0441\u043A\u043E\u043F\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0438\u043C\u044F \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u043E\u0439:", err);
          }
        });
      }
    }
    const cmdsSection = scrollableContent.createDiv({ cls: "vn-dsl-sidebar-section" });
    const cmdsHeader = cmdsSection.createDiv({ cls: "vn-dsl-sidebar-section-header" });
    cmdsHeader.createEl("h4", { text: "\u041A\u043E\u043C\u0430\u043D\u0434\u044B \u0441\u0438\u0433\u043D\u0430\u0442\u0443\u0440" });
    const editCmdsBtn = cmdsHeader.createEl("button", { text: "\u0420\u0435\u0434\u0430\u043A\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C", cls: "vn-dsl-btn-edit" });
    editCmdsBtn.addEventListener("mousedown", () => {
      this.isEditingCommands = true;
      this.editedCommands = Array.from(registries.commands.entries()).map(([name, def]) => {
        return {
          name,
          description: def.description || "",
          category: def.category || "builtin",
          argsStr: this.formatArgsShorthand(def.args)
        };
      });
      this.updateView();
    });
    if (registries.commands.size === 0) {
      cmdsSection.createEl("p", { text: "\u041A\u043E\u043C\u0430\u043D\u0434\u044B \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u044B", cls: "vn-dsl-muted-text" });
    } else {
      const cmdsList = cmdsSection.createEl("ul", { cls: "vn-dsl-sidebar-list" });
      for (const name of registries.commands.keys()) {
        cmdsList.createEl("li", { text: name });
      }
    }
    const exportSection = container.createDiv({ cls: "vn-dsl-sidebar-section vn-dsl-export-section" });
    exportSection.createEl("h4", { text: "\u041F\u0430\u043D\u0435\u043B\u044C \u0443\u043F\u0440\u0430\u0432\u043B\u0435\u043D\u0438\u044F" });
    const rdsToggleRow = exportSection.createDiv({ cls: "vn-dsl-sidebar-toggle-row" });
    const checkbox = rdsToggleRow.createEl("input", {
      type: "checkbox"
    });
    checkbox.id = "vn-dsl-rds-toggle";
    checkbox.checked = this.plugin.settings.exportToRDS;
    checkbox.addEventListener("change", async (e) => {
      this.plugin.settings.exportToRDS = e.target.checked;
      await this.plugin.saveSettings();
      new import_obsidian.Notice(this.plugin.settings.exportToRDS ? "\u0412\u043A\u043B\u044E\u0447\u0435\u043D \u0440\u0435\u0436\u0438\u043C \u0441\u043E\u0432\u043C\u0435\u0441\u0442\u0438\u043C\u043E\u0441\u0442\u0438 \u0441 Unity RDS" : "\u0412\u043A\u043B\u044E\u0447\u0435\u043D \u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u043D\u044B\u0439 \u0440\u0435\u0436\u0438\u043C \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430 JSON");
      this.updateView();
    });
    const label = rdsToggleRow.createEl("label", {
      text: "\u0420\u0435\u0436\u0438\u043C Unity RDS",
      cls: "vn-dsl-toggle-label"
    });
    label.setAttribute("for", "vn-dsl-rds-toggle");
    if (this.plugin.settings.exportToRDS) {
      const splitToggleRow = exportSection.createDiv({ cls: "vn-dsl-sidebar-toggle-row nested" });
      const splitCheckbox = splitToggleRow.createEl("input", {
        type: "checkbox"
      });
      splitCheckbox.id = "vn-dsl-split-toggle";
      splitCheckbox.checked = this.plugin.settings.multiFileExport;
      splitCheckbox.addEventListener("change", async (e) => {
        this.plugin.settings.multiFileExport = e.target.checked;
        await this.plugin.saveSettings();
        new import_obsidian.Notice(this.plugin.settings.multiFileExport ? "\u0412\u043A\u043B\u044E\u0447\u0435\u043D \u0440\u0430\u0437\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 (manifest.json + \u043F\u0430\u043F\u043A\u0430 data)" : "\u0412\u043A\u043B\u044E\u0447\u0435\u043D \u043C\u043E\u043D\u043E\u043B\u0438\u0442\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 \u0432 \u043E\u0434\u0438\u043D JSON");
        this.updateView();
      });
      const splitLabel = splitToggleRow.createEl("label", {
        text: "\u0420\u0430\u0437\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 (Multi-file)",
        cls: "vn-dsl-toggle-label"
      });
      splitLabel.setAttribute("for", "vn-dsl-split-toggle");
    }
    const lintBtn = exportSection.createEl("button", {
      text: "\u041F\u0440\u043E\u0432\u0435\u0440\u0438\u0442\u044C \u043E\u0448\u0438\u0431\u043A\u0438",
      cls: "vn-dsl-btn-primary vn-dsl-btn-lint"
    });
    lintBtn.addEventListener("mousedown", () => {
      this.app.commands.executeCommandById("vn-dsl-plugin:lint-current-file");
    });
    const exportBtn = exportSection.createEl("button", {
      text: "\u042D\u043A\u0441\u043F\u043E\u0440\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0432 JSON",
      cls: "vn-dsl-btn-primary vn-dsl-btn-export-all"
    });
    exportBtn.addEventListener("mousedown", () => {
      this.app.commands.executeCommandById("vn-dsl-plugin:export-project-json");
    });
  }
  // Вспомогательный метод для выполнения скролла после перерисовки DOM
  triggerScrollIfNeeded(container) {
    if (this.shouldScrollToBottom) {
      this.shouldScrollToBottom = false;
      requestAnimationFrame(() => {
        container.scrollTop = container.scrollHeight;
      });
    }
  }
  async saveVariablesToConfig() {
    const variablesObj = {};
    this.editedVariables.forEach((v) => {
      const trimmedName = v.name.trim();
      if (!trimmedName) return;
      if (v.type === "enum") {
        const values = v.enumValuesStr.split(",").map((val) => val.trim()).filter((val) => val.length > 0);
        variablesObj[trimmedName] = {
          type: "enum",
          values
        };
      } else {
        variablesObj[trimmedName] = v.type;
      }
    });
    this.plugin.settings.variables = variablesObj;
    await this.plugin.saveSettings();
    this.plugin.getRegistryManager().loadFromSettings(this.plugin.settings);
    this.plugin.refreshActiveEditors();
  }
  async saveCharactersToConfig() {
    const charsList = this.editedCharacters.map((c) => c.trim()).filter((c) => c.length > 0);
    this.plugin.settings.characters = charsList;
    await this.plugin.saveSettings();
    this.plugin.getRegistryManager().loadFromSettings(this.plugin.settings);
    this.plugin.refreshActiveEditors();
  }
  async saveCommandsToConfig() {
    const commandsObj = {};
    this.editedCommands.forEach((c) => {
      const trimmedName = c.name.trim();
      if (!trimmedName) return;
      commandsObj[trimmedName] = {
        description: c.description.trim(),
        category: c.category,
        args: this.parseArgsShorthand(c.argsStr)
      };
    });
    this.plugin.settings.commands = commandsObj;
    await this.plugin.saveSettings();
    this.plugin.getRegistryManager().loadFromSettings(this.plugin.settings);
    this.plugin.refreshActiveEditors();
  }
  formatArgsShorthand(args) {
    if (!args || args.length === 0) return "";
    return args.map((a) => {
      let suffix = "";
      if (a.optional) suffix = "?";
      if (a.variadic) suffix = "...";
      return `${a.name}:${a.type}${suffix}`;
    }).join(", ");
  }
  parseArgsShorthand(str) {
    if (!str || !str.trim()) return [];
    return str.split(",").map((part) => {
      const cleanPart = part.trim();
      if (!cleanPart) return null;
      const colonIdx = cleanPart.indexOf(":");
      if (colonIdx === -1) {
        return { name: cleanPart, type: "string", optional: false, Mail: false };
      }
      const rawName = cleanPart.substring(0, colonIdx).trim();
      let rawType = cleanPart.substring(colonIdx + 1).trim();
      let optional = false;
      let variadic = false;
      if (rawType.endsWith("?")) {
        optional = true;
        rawType = rawType.slice(0, -1).trim();
      } else if (rawType.endsWith("...")) {
        variadic = true;
        rawType = rawType.slice(0, -3).trim();
      }
      return {
        name: rawName,
        type: rawType,
        optional,
        variadic
      };
    }).filter((a) => a !== null);
  }
};

// src/main.ts
var DEFAULT_SETTINGS = {
  accentColor: "#569cd6",
  characterColor: "#569cd6",
  commandColor: "#c792ea",
  variableColor: "#a0a0a0",
  operatorColor: "#ff9f43",
  transitionColor: "#4fc1ff",
  exportToRDS: false,
  multiFileExport: false,
  characters: ["\u0410\u043B\u0438\u0441\u0430", "\u0421\u0430\u0448\u0430", "\u0418\u0433\u0440\u043E\u043A"],
  variables: {
    "\u0410\u043B\u0438\u0441\u0430.\u041B\u044E\u0431\u043E\u0432\u044C": "var",
    "\u0421\u0430\u0448\u0430.\u041D\u0430\u0441\u0442\u0440\u043E\u0435\u043D\u0438\u0435": "var",
    "\u0418\u0433\u0440\u043E\u043A.\u0417\u0434\u043E\u0440\u043E\u0432\u044C\u0435": "int",
    "\u0413\u043B\u043E\u0431\u0430\u043B\u044C\u043D\u044B\u0439.\u0412\u0440\u0435\u043C\u044F\u0421\u0443\u0442\u043E\u043A": { type: "enum", values: ["\u0423\u0442\u0440\u043E", "\u0414\u0435\u043D\u044C", "\u0412\u0435\u0447\u0435\u0440", "\u041D\u043E\u0447\u044C"] }
  },
  commands: {
    "\u0420\u0435\u043F\u043B\u0438\u043A\u0430": {
      description: "\u041F\u043E\u043A\u0430\u0437\u044B\u0432\u0430\u0435\u0442 \u0440\u0435\u043F\u043B\u0438\u043A\u0443 \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0430",
      category: "builtin",
      args: [
        { name: "character", type: "character" },
        { name: "text", type: "string" }
      ]
    },
    "\u0421\u043F\u0440\u0430\u0439\u0442": {
      description: "\u041E\u0442\u043E\u0431\u0440\u0430\u0436\u0430\u0435\u0442 \u0441\u043F\u0440\u0430\u0439\u0442",
      category: "builtin",
      args: [
        { name: "position", type: "number" },
        { name: "image", type: "wikilink-image" }
      ]
    },
    "\u0424\u043E\u043D": {
      description: "\u0423\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0435\u0442 \u0444\u043E\u043D",
      category: "builtin",
      args: [
        { name: "image", type: "wikilink-image" }
      ]
    },
    "\u0417\u0432\u0443\u043A": {
      description: "\u041F\u0440\u043E\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 \u0437\u0432\u0443\u043A",
      category: "builtin",
      args: [
        { name: "file", type: "media-file" }
      ]
    },
    "\u0415\u0441\u043B\u0438": {
      description: "\u0423\u0441\u043B\u043E\u0432\u043D\u044B\u0439 \u043F\u0435\u0440\u0435\u0445\u043E\u0434",
      category: "builtin",
      args: [
        { name: "condition", type: "expression" },
        { name: "target", type: "wikilink", optional: true }
      ]
    },
    "\u0418\u043D\u0430\u0447\u0435 \u0415\u0441\u043B\u0438": {
      description: "\u0412\u0435\u0442\u043A\u0430 \u0434\u043B\u044F \u043B\u043E\u0436\u043D\u043E\u0433\u043E \u0443\u0441\u043B\u043E\u0432\u0438\u044F",
      category: "builtin",
      args: [
        { name: "condition", type: "expression" },
        { name: "target", type: "wikilink", optional: true }
      ]
    },
    "\u0412\u044B\u0431\u043E\u0440": {
      description: "\u041C\u0435\u043D\u044E \u0432\u044B\u0431\u043E\u0440\u0430",
      category: "builtin",
      args: [
        { name: "options", type: "choice-option", variadic: true }
      ]
    }
  }
};
var VNDslPlugin = class extends import_obsidian2.Plugin {
  async onload() {
    console.log("\u2705 VN-DSL: onload() \u0432\u044B\u0437\u0432\u0430\u043D");
    await this.loadSettings();
    try {
      this.registryManager = new RegistryManager();
      this.linker = new Linker();
      this.linter = new Linter(this.registryManager, this.linker);
      this.registryManager.loadFromSettings(this.settings);
      console.log("\u2705 VN-DSL: \u041C\u043E\u0434\u0443\u043B\u0438 \u0438\u043D\u0438\u0446\u0438\u0430\u043B\u0438\u0437\u0438\u0440\u043E\u0432\u0430\u043D\u044B");
    } catch (error) {
      console.error("\u274C VN-DSL: \u041E\u0448\u0438\u0431\u043A\u0430 \u0438\u043D\u0438\u0446\u0438\u0430\u043B\u0438\u0437\u0430\u0446\u0438\u0438 \u043C\u043E\u0434\u0443\u043B\u0435\u0439", error);
      new import_obsidian2.Notice(`\u274C VN-DSL: \u041E\u0448\u0438\u0431\u043A\u0430 \u0438\u043D\u0438\u0446\u0438\u0430\u043B\u0438\u0437\u0430\u0446\u0438\u0438
${error}`);
      return;
    }
    this.addSettingTab(new VNDslSettingTab(this.app, this));
    this.registerView(
      VIEW_TYPE_VN_DSL,
      (leaf) => new VNDslSidebarView(leaf, this)
    );
    this.addRibbonIcon("list", "VN-DSL \u041F\u0430\u043D\u0435\u043B\u044C", () => {
      this.activateView();
    });
    this.addCommand({
      id: "open-vndsl-sidebar",
      name: "VN-DSL: \u041E\u0442\u043A\u0440\u044B\u0442\u044C \u0431\u043E\u043A\u043E\u0432\u0443\u044E \u043F\u0430\u043D\u0435\u043B\u044C",
      callback: () => this.activateView()
    });
    this.addCommand({
      id: "lint-current-file",
      name: "VN-DSL: \u041F\u0440\u043E\u0432\u0435\u0440\u0438\u0442\u044C \u0442\u0435\u043A\u0443\u0449\u0438\u0439 \u0444\u0430\u0439\u043B",
      callback: () => this.lintCurrentFile()
    });
    this.addCommand({
      id: "export-project-json",
      name: "VN-DSL: \u042D\u043A\u0441\u043F\u043E\u0440\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0441\u0446\u0435\u043D\u0443 \u0438 \u0441\u0432\u044F\u0437\u0430\u043D\u043D\u044B\u0435",
      callback: () => this.exportProjectToJson()
    });
    this.registerEditorExtension(
      createVNDslExtension(this.registryManager, this.linker, this.app)
    );
    this.updateThemeColors();
    new import_obsidian2.Notice("\u{1F389} VN-DSL \u043F\u043B\u0430\u0433\u0438\u043D \u0437\u0430\u0433\u0440\u0443\u0436\u0435\u043D!");
  }
  refreshActiveEditors() {
    this.app.workspace.iterateAllLeaves((leaf) => {
      if (leaf.view instanceof import_obsidian2.MarkdownView) {
        const editor = leaf.view.editor;
        const cmView = editor.cm;
        if (cmView && typeof cmView.dispatch === "function") {
          cmView.dispatch({
            effects: [forceUpdateEffect.of()]
          });
        }
      }
    });
  }
  updateThemeColors() {
    const root = document.documentElement;
    root.style.setProperty("--vn-accent-color", this.settings.accentColor);
    root.style.setProperty("--vn-character-color", this.settings.characterColor);
    root.style.setProperty("--vn-variable-color", this.settings.variableColor);
    root.style.setProperty("--vn-command-color", this.settings.commandColor);
    root.style.setProperty("--vn-operator-color", this.settings.operatorColor);
    root.style.setProperty("--vn-transition-color", this.settings.transitionColor);
  }
  async loadSettings() {
    this.settings = Object.assign({}, DEFAULT_SETTINGS, await this.loadData());
  }
  async saveSettings() {
    await this.saveData(this.settings);
  }
  getRegistryManager() {
    return this.registryManager;
  }
  getLinter() {
    return this.linter;
  }
  async activateView() {
    const { workspace } = this.app;
    let leaf = workspace.getLeavesOfType(VIEW_TYPE_VN_DSL)[0];
    if (!leaf) {
      const rightLeaf = workspace.getRightLeaf(false);
      if (rightLeaf) {
        await rightLeaf.setViewState({
          type: VIEW_TYPE_VN_DSL,
          active: true
        });
        leaf = workspace.getLeavesOfType(VIEW_TYPE_VN_DSL)[0];
      }
    }
    if (leaf) {
      workspace.revealLeaf(leaf);
    }
  }
  async lintCurrentFile() {
    var _a;
    const file = this.app.workspace.getActiveFile();
    if (!file || file.extension !== "md") {
      new import_obsidian2.Notice("\u26A0\uFE0F \u041E\u0442\u043A\u0440\u043E\u0439\u0442\u0435 .md \u0444\u0430\u0439\u043B \u0434\u043B\u044F \u043F\u0440\u043E\u0432\u0435\u0440\u043A\u0438");
      return;
    }
    if (!this.isSceneFile(file)) {
      new import_obsidian2.Notice("\u2139\uFE0F \u042D\u0442\u043E\u0442 \u0444\u0430\u0439\u043B \u043D\u0435 \u044F\u0432\u043B\u044F\u0435\u0442\u0441\u044F \u0441\u0446\u0435\u043D\u043E\u0439 VN-DSL (\u043E\u0442\u0441\u0443\u0442\u0441\u0442\u0432\u0443\u0435\u0442 scene_id \u0432\u043E frontmatter)");
      return;
    }
    try {
      const content = await this.app.vault.read(file);
      const sceneId = file.basename;
      this.linker.clear();
      const diagnostics = this.linter.lint(content, sceneId);
      if (diagnostics.length === 0) {
        new import_obsidian2.Notice(`\u2705 ${file.name}: \u041E\u0448\u0438\u0431\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u043E`);
      } else {
        new import_obsidian2.Notice(`\u26A0\uFE0F ${file.name}: \u041D\u0430\u0439\u0434\u0435\u043D\u043E ${diagnostics.length} \u043E\u0448\u0438\u0431\u043E\u043A`);
      }
      const view = (_a = this.app.workspace.getLeavesOfType(VIEW_TYPE_VN_DSL)[0]) == null ? void 0 : _a.view;
      if (view) view.updateView();
    } catch (error) {
      new import_obsidian2.Notice(`\u274C \u041E\u0448\u0438\u0431\u043A\u0430: ${error}`);
    }
  }
  async calculateSHA256(text) {
    const msgBuffer = new TextEncoder().encode(text);
    const hashBuffer = await crypto.subtle.digest("SHA-256", msgBuffer);
    const hashArray = Array.from(new Uint8Array(hashBuffer));
    const hashHex = hashArray.map((b) => b.toString(16).padStart(2, "0")).join("");
    return hashHex;
  }
  async ensureFolderExists(path) {
    const folder = this.app.vault.getAbstractFileByPath(path);
    if (!folder) {
      await this.app.vault.createFolder(path);
    }
  }
  async exportProjectToJson() {
    var _a, _b;
    console.log("\u{1F680} [VN-DSL] \u041D\u0430\u0447\u0438\u043D\u0430\u044E \u044D\u043A\u0441\u043F\u043E\u0440\u0442 \u0441\u0446\u0435\u043D\u044B \u0438 \u0441\u0432\u044F\u0437\u0430\u043D\u043D\u044B\u0445...");
    const activeFile = this.app.workspace.getActiveFile();
    if (!activeFile || activeFile.extension !== "md") {
      new import_obsidian2.Notice("\u26A0\uFE0F \u041E\u0442\u043A\u0440\u043E\u0439\u0442\u0435 .md \u0444\u0430\u0439\u043B \u0441\u0446\u0435\u043D\u044B \u0434\u043B\u044F \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430");
      return;
    }
    try {
      const startContent = await this.app.vault.read(activeFile);
      const startMetadata = parseFrontmatter(startContent);
      if (!startMetadata.scene_id) {
        new import_obsidian2.Notice("\u26A0\uFE0F \u042D\u0442\u043E\u0442 \u0444\u0430\u0439\u043B \u043D\u0435 \u044F\u0432\u043B\u044F\u0435\u0442\u0441\u044F \u0441\u0446\u0435\u043D\u043E\u0439 (\u043D\u0435\u0442 scene_id \u0432 frontmatter)");
        return;
      }
      new import_obsidian2.Notice(`\u{1F680} \u042D\u043A\u0441\u043F\u043E\u0440\u0442 \u043E\u0442 ${activeFile.basename}...`);
      this.linker.clear();
      const queue = [
        { file: activeFile }
      ];
      const visitedSceneIds = /* @__PURE__ */ new Set();
      const astMap = /* @__PURE__ */ new Map();
      const characters = this.registryManager.getRegistries().characters;
      const tempExporter = new Exporter(this.linker, this.registryManager, /* @__PURE__ */ new Map());
      while (queue.length > 0) {
        const { file: currentFile } = queue.shift();
        try {
          const content = await this.app.vault.read(currentFile);
          const metadata = parseFrontmatter(content);
          const body = extractSceneBody(content);
          const sceneId = metadata.scene_id || currentFile.basename;
          if (visitedSceneIds.has(sceneId)) continue;
          visitedSceneIds.add(sceneId);
          const lexer = new Lexer(body);
          const tokens = lexer.tokenize();
          const parser = new Parser(tokens, { characters });
          const ast = parser.parse();
          ast.sceneId = sceneId;
          astMap.set(sceneId, { ast, metadata, file: currentFile });
          this.linker.addScene(ast);
          const links = tempExporter.extractSceneLinks(ast);
          for (const linkTarget of links) {
            const resolvedFile = this.app.metadataCache.getFirstLinkpathDest(
              linkTarget,
              currentFile.path
            );
            if (resolvedFile && resolvedFile.extension === "md") {
              if (resolvedFile.path.startsWith(".")) continue;
              const targetContent = await this.app.vault.read(resolvedFile);
              const targetMetadata = parseFrontmatter(targetContent);
              if (!targetMetadata.scene_id) continue;
              const targetSceneId = targetMetadata.scene_id;
              if (!visitedSceneIds.has(targetSceneId)) {
                queue.push({ file: resolvedFile });
              }
            }
          }
        } catch (error) {
          console.error(`\u274C \u041E\u0448\u0438\u0431\u043A\u0430 \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430 ${currentFile.path}`, error);
        }
      }
      const linkerErrors = this.linker.validate();
      const relevantErrors = linkerErrors.filter((e) => visitedSceneIds.has(e.sceneId));
      if (relevantErrors.length > 0) {
        new import_obsidian2.Notice(`\u26A0\uFE0F \u041D\u0430\u0439\u0434\u0435\u043D\u043E ${relevantErrors.length} \u043E\u0448\u0438\u0431\u043E\u043A \u0441\u0432\u044F\u0437\u044B\u0432\u0430\u043D\u0438\u044F! \u041F\u0440\u043E\u0432\u0435\u0440\u044C\u0442\u0435 \u043F\u0430\u043D\u0435\u043B\u044C.`, 8e3);
      }
      const fileToSceneId = /* @__PURE__ */ new Map();
      for (const [sceneId, data] of astMap.entries()) {
        fileToSceneId.set(data.file.basename, sceneId);
      }
      const exporter = this.settings.exportToRDS ? new RDSExporter(this.linker, this.registryManager, fileToSceneId) : new Exporter(this.linker, this.registryManager, fileToSceneId);
      const timestamp = (/* @__PURE__ */ new Date()).toISOString().replace("T", "_").replace(/\..+/, "").replace(/:/g, "-");
      const isRDSAndSplit = this.settings.exportToRDS && this.settings.multiFileExport;
      if (isRDSAndSplit) {
        const exportsPath = "exports";
        const buildId = `export_${timestamp}`;
        const buildPath = `${exportsPath}/${buildId}`;
        const dataPath = `${buildPath}/data`;
        await this.ensureFolderExists(exportsPath);
        await this.ensureFolderExists(buildPath);
        await this.ensureFolderExists(dataPath);
        const manifestScenes = [];
        for (const [sceneId, data] of astMap.entries()) {
          try {
            const exported = exporter.exportScene(data.ast, data.metadata);
            const fileContent = JSON.stringify(exported, null, 2);
            const rawLinks = exporter.extractSceneLinks(data.ast);
            const resolvedLinks = rawLinks.map((link) => {
              const resolvedFile = this.app.metadataCache.getFirstLinkpathDest(link, data.file.path);
              if (resolvedFile) {
                const targetData = astMap.get(resolvedFile.basename);
                if (targetData) {
                  return targetData.metadata.scene_id || resolvedFile.basename;
                }
              }
              return fileToSceneId.get(link) || link;
            });
            const hashValue = await this.calculateSHA256(fileContent);
            const sizeBytes = new TextEncoder().encode(fileContent).length;
            const fileName = `${sceneId}.json`;
            manifestScenes.push({
              scene_id: sceneId,
              file_name: fileName,
              hash: hashValue,
              size_bytes: sizeBytes,
              links: Array.from(new Set(resolvedLinks))
            });
            const sceneFilePath = `${dataPath}/${fileName}`;
            await this.app.vault.create(sceneFilePath, fileContent);
          } catch (error) {
            console.error(`\u274C \u041E\u0448\u0438\u0431\u043A\u0430 \u0440\u0430\u0437\u0434\u0435\u043B\u044C\u043D\u043E\u0433\u043E \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430 \u0441\u0446\u0435\u043D\u044B ${sceneId}`, error);
          }
        }
        const manifest = {
          build_id: buildId,
          generated_at: (/* @__PURE__ */ new Date()).toISOString(),
          entry_scene: ((_a = astMap.get(activeFile.basename)) == null ? void 0 : _a.metadata.scene_id) || activeFile.basename,
          total_scenes: manifestScenes.length,
          scenes: manifestScenes
        };
        const manifestContent = JSON.stringify(manifest, null, 2);
        const manifestPath = `${buildPath}/manifest.json`;
        await this.app.vault.create(manifestPath, manifestContent);
        new import_obsidian2.Notice(`\u2705 \u0420\u0430\u0437\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 \u0443\u0441\u043F\u0435\u0448\u043D\u043E \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D \u2192 ${buildPath}`, 8e3);
        const manifestFile = this.app.vault.getAbstractFileByPath(manifestPath);
        if (manifestFile) {
          await this.app.workspace.getLeaf().openFile(manifestFile);
        }
      } else {
        const scenes = [];
        for (const [sceneId, data] of astMap.entries()) {
          try {
            const exported = exporter.exportScene(data.ast, data.metadata);
            scenes.push(exported);
          } catch (error) {
            console.error(`\u274C \u041E\u0448\u0438\u0431\u043A\u0430 \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430 \u0441\u0446\u0435\u043D\u044B ${sceneId}`, error);
          }
        }
        const project = {
          version: "1.0.0",
          generated_at: (/* @__PURE__ */ new Date()).toISOString(),
          entry_scene: ((_b = astMap.get(activeFile.basename)) == null ? void 0 : _b.metadata.scene_id) || activeFile.basename,
          total_scenes: scenes.length,
          scenes
        };
        const jsonContent = JSON.stringify(project, null, 2);
        const exportFileName = `${activeFile.basename}_export_${timestamp}.json`;
        const exportPath = `export/${exportFileName}`;
        await this.ensureFolderExists("export");
        await this.app.vault.create(exportPath, jsonContent);
        new import_obsidian2.Notice(`\u2705 \u041C\u043E\u043D\u043E\u043B\u0438\u0442\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D \u2192 ${exportPath}`, 8e3);
        const exportedFile = this.app.vault.getAbstractFileByPath(exportPath);
        if (exportedFile) {
          await this.app.workspace.getLeaf().openFile(exportedFile);
        }
      }
    } catch (error) {
      const errorMsg = error instanceof Error ? error.message : String(error);
      new import_obsidian2.Notice(`\u274C \u041E\u0448\u0438\u0431\u043A\u0430 \u044D\u043A\u0441\u043F\u043E\u0440\u0442\u0430: ${errorMsg}`, 15e3);
    }
  }
  isSceneFile(file) {
    var _a;
    const cache = this.app.metadataCache.getFileCache(file);
    const sceneId = (_a = cache == null ? void 0 : cache.frontmatter) == null ? void 0 : _a.scene_id;
    return typeof sceneId === "string" && sceneId.trim().length > 0;
  }
  onunload() {
    var _a, _b;
    console.log("VN-DSL: \u041F\u043B\u0430\u0433\u0438\u043D \u0432\u044B\u0433\u0440\u0443\u0436\u0435\u043D");
    (_a = this.registryManager) == null ? void 0 : _a.clear();
    (_b = this.linker) == null ? void 0 : _b.clear();
  }
};
var VNDslSettingTab = class extends import_obsidian2.PluginSettingTab {
  constructor(app, plugin) {
    super(app, plugin);
    this.plugin = plugin;
  }
  display() {
    const { containerEl } = this;
    containerEl.empty();
    containerEl.createEl("h2", { text: "VN-DSL: \u041D\u0430\u0441\u0442\u0440\u043E\u0439\u043A\u0438 \u043F\u043B\u0430\u0433\u0438\u043D\u0430" });
    containerEl.createEl("p", {
      text: "\u041D\u0430\u0441\u0442\u0440\u043E\u0439\u043A\u0430 \u0446\u0432\u0435\u0442\u043E\u0432\u043E\u0433\u043E \u043E\u0444\u043E\u0440\u043C\u043B\u0435\u043D\u0438\u044F \u0441\u0438\u043D\u0442\u0430\u043A\u0441\u0438\u0441\u0430 \u0438 \u0431\u043E\u043A\u043E\u0432\u043E\u0439 \u043F\u0430\u043D\u0435\u043B\u0438 \u043F\u043B\u0430\u0433\u0438\u043D\u0430.",
      cls: "vn-dsl-muted-text"
    });
    new import_obsidian2.Setting(containerEl).setName("\u0410\u043A\u0446\u0435\u043D\u0442\u043D\u044B\u0439 \u0446\u0432\u0435\u0442 \u0438\u043D\u0442\u0435\u0440\u0444\u0435\u0439\u0441\u0430").setDesc("\u041E\u0441\u043D\u043E\u0432\u043D\u043E\u0439 \u0446\u0432\u0435\u0442 \u0434\u043B\u044F \u043A\u043D\u043E\u043F\u043E\u043A, \u0430\u043A\u0442\u0438\u0432\u043D\u044B\u0445 \u044D\u043B\u0435\u043C\u0435\u043D\u0442\u043E\u0432 \u0438 \u0440\u0430\u043C\u043E\u043A \u0431\u043E\u043A\u043E\u0432\u043E\u0439 \u043F\u0430\u043D\u0435\u043B\u0438.").addColorPicker(
      (color) => color.setValue(this.plugin.settings.accentColor).onChange(async (value) => {
        this.plugin.settings.accentColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0426\u0432\u0435\u0442 \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0435\u0439").setDesc("\u0426\u0432\u0435\u0442 \u0438\u043C\u0435\u043D \u043F\u0435\u0440\u0441\u043E\u043D\u0430\u0436\u0435\u0439 \u0432 \u043D\u0430\u0447\u0430\u043B\u0435 \u0441\u0442\u0440\u043E\u043A \u0440\u0435\u043F\u043B\u0438\u043A.").addColorPicker(
      (color) => color.setValue(this.plugin.settings.characterColor).onChange(async (value) => {
        this.plugin.settings.characterColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0426\u0432\u0435\u0442 \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0445").setDesc("\u0426\u0432\u0435\u0442 \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0445 \u043F\u0440\u043E\u0435\u043A\u0442\u0430 \u0438 \u0432\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0445 \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0445 (temp.*).").addColorPicker(
      (color) => color.setValue(this.plugin.settings.variableColor).onChange(async (value) => {
        this.plugin.settings.variableColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0426\u0432\u0435\u0442 \u0441\u0438\u0441\u0442\u0435\u043C\u043D\u044B\u0445 \u043A\u043E\u043C\u0430\u043D\u0434").setDesc("\u0426\u0432\u0435\u0442 \u0443\u043F\u0440\u0430\u0432\u043B\u044F\u044E\u0449\u0438\u0445 \u043E\u043F\u0435\u0440\u0430\u0442\u043E\u0440\u043E\u0432 (\u0415\u0441\u043B\u0438, \u0412\u044B\u0431\u043E\u0440, \u0418\u043D\u0430\u0447\u0435 \u0438 \u0442.\u0434.) \u0438 \u0441\u0438\u0433\u043D\u0430\u0442\u0443\u0440\u043D\u044B\u0445 \u043A\u043E\u043C\u0430\u043D\u0434.").addColorPicker(
      (color) => color.setValue(this.plugin.settings.commandColor).onChange(async (value) => {
        this.plugin.settings.commandColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0426\u0432\u0435\u0442 \u043E\u043F\u0435\u0440\u0430\u0442\u043E\u0440\u043E\u0432").setDesc("\u0426\u0432\u0435\u0442 \u043C\u0430\u0442\u0435\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438\u0445 \u0438 \u043B\u043E\u0433\u0438\u0447\u0435\u0441\u043A\u0438\u0445 \u043E\u043F\u0435\u0440\u0430\u0442\u043E\u0440\u043E\u0432 \u0441\u0440\u0430\u0432\u043D\u0435\u043D\u0438\u044F.").addColorPicker(
      (color) => color.setValue(this.plugin.settings.operatorColor).onChange(async (value) => {
        this.plugin.settings.operatorColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0426\u0432\u0435\u0442 \u043F\u0435\u0440\u0435\u0445\u043E\u0434\u043E\u0432 (\u0432\u0438\u043A\u0438\u0441\u0441\u044B\u043B\u043E\u043A)").setDesc("\u0426\u0432\u0435\u0442 \u0441\u0441\u044B\u043B\u043E\u043A \u043D\u0430 \u0434\u0440\u0443\u0433\u0438\u0435 \u0441\u0446\u0435\u043D\u044B \u0432\u0438\u0434\u0430 [[\u0421\u0446\u0435\u043D\u0430]] \u0438\u043B\u0438 \u0432\u044B\u0437\u043E\u0432\u043E\u0432 ![[\u0421\u0446\u0435\u043D\u0430]].").addColorPicker(
      (color) => color.setValue(this.plugin.settings.transitionColor).onChange(async (value) => {
        this.plugin.settings.transitionColor = value;
        await this.plugin.saveSettings();
        this.plugin.updateThemeColors();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u042D\u043A\u0441\u043F\u043E\u0440\u0442 \u0434\u043B\u044F RDS (Unity)").setDesc("\u041F\u0440\u0438 \u0432\u043A\u043B\u044E\u0447\u0435\u043D\u0438\u0438 \u043F\u043B\u0430\u0433\u0438\u043D \u0433\u0435\u043D\u0435\u0440\u0438\u0440\u0443\u0435\u0442 \u0441\u0442\u0440\u043E\u0433\u043E \u0442\u0438\u043F\u0438\u0437\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0439 \u0433\u0440\u0430\u0444, \u0441\u043E\u0432\u043C\u0435\u0441\u0442\u0438\u043C\u044B\u0439 \u0441 C#-\u043D\u043E\u0434\u0430\u043C\u0438 Unity RDS.").addToggle(
      (toggle) => toggle.setValue(this.plugin.settings.exportToRDS).onChange(async (value) => {
        var _a;
        this.plugin.settings.exportToRDS = value;
        await this.plugin.saveSettings();
        const view = (_a = this.app.workspace.getLeavesOfType(VIEW_TYPE_VN_DSL)[0]) == null ? void 0 : _a.view;
        if (view) view.updateView();
      })
    );
    new import_obsidian2.Setting(containerEl).setName("\u0420\u0430\u0437\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u044D\u043A\u0441\u043F\u043E\u0440\u0442 (Multi-file)").setDesc("\u0420\u0430\u0437\u0431\u0438\u0432\u0430\u0435\u0442 \u0441\u0446\u0435\u043D\u044B \u043D\u0430 \u043E\u0442\u0434\u0435\u043B\u044C\u043D\u044B\u0435 \u0444\u0430\u0439\u043B\u044B JSON \u0438 \u0441\u043E\u0431\u0438\u0440\u0430\u0435\u0442 \u043E\u0431\u0449\u0438\u0439 \u043C\u0430\u043D\u0438\u0444\u0435\u0441\u0442. \u041E\u043F\u0446\u0438\u044F \u043F\u0440\u0438\u043C\u0435\u043D\u044F\u0435\u0442\u0441\u044F \u0442\u043E\u043B\u044C\u043A\u043E \u0432 \u0440\u0435\u0436\u0438\u043C\u0435 RDS.").addToggle(
      (toggle) => toggle.setValue(this.plugin.settings.multiFileExport).onChange(async (value) => {
        var _a;
        this.plugin.settings.multiFileExport = value;
        await this.plugin.saveSettings();
        const view = (_a = this.app.workspace.getLeavesOfType(VIEW_TYPE_VN_DSL)[0]) == null ? void 0 : _a.view;
        if (view) view.updateView();
      })
    );
  }
};
/*! Bundled license information:

js-yaml/dist/js-yaml.mjs:
  (*! js-yaml 4.2.0 https://github.com/nodeca/js-yaml @license MIT *)
*/
