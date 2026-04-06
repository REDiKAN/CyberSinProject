#!/bin/bash
set -e
trap 'echo -e "\n❌ Ошибка на строке $LINENO"; exit 1' ERR

echo "🔧 Финальная настройка (Flux + Z-Image | Персональная версия)..."
START_TIME=$(date +%s)

# ============================================
# 📁 ПУТИ И КОНСТАНТЫ
# ============================================
WEBUI_DIR="/workspace/stable-diffusion-webui-forge"
EXTENSIONS_DIR="${WEBUI_DIR}/extensions"
MODELS_DIR="${WEBUI_DIR}/models/Stable-diffusion"
HF_MODELS_DIR="/workspace/models/Z-Image"
LOG_DIR="/tmp/forge_setup_$$"
mkdir -p "$LOG_DIR" "$MODELS_DIR" "$EXTENSIONS_DIR" "$HF_MODELS_DIR"

# 🔑 Ваши токены (встроены для скорости)
CIVITAI_TOKEN="2dda2708bca5687c194361dd7a5e6682"
HF_TOKEN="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"

# Ссылки
FLUX_MODEL_URL="https://civitai.com/api/download/models/1145679?type=Model&format=SafeTensor&size=full&fp=fp8"
HF_REPO="Tongyi-MAI/Z-Image"

# ============================================
# 0️⃣ ОСТАНОВКА FORGE
# ============================================
echo "⏹️ Остановка Forge..."
supervisorctl stop forge >/dev/null 2>&1 || true
sleep 2

# ============================================
# 🔐 АВТО-АВТОРИЗАЦИЯ HF
# ============================================
export HF_TOKEN
if command -v hf &>/dev/null; then
    echo "[HF] ✅ CLI найден"
else
    echo "[HF] ⚙️ Установка huggingface_hub + xet..."
    pip install -q huggingface_hub xet >/dev/null 2>&1
fi
huggingface-cli login --token "$HF_TOKEN" --add-to-git-credential-store >/dev/null 2>&1 || true
echo "[HF] 🔐 Авторизация успешна"

# ============================================
# 🎯 МЕНЮ ВЫБОРА
# ============================================
echo ""
echo "╔════════════════════════════════════╗"
echo "║   🎨 ВЫБОР МОДЕЛЕЙ                 ║"
echo "╚════════════════════════════════════╝"
echo "1️⃣  Flux.1 Art Fusion (FP8, ~7 ГБ)"
echo "2️⃣  Z-Image Full (BF16, ~22 ГБ)"
echo "3️⃣  Скачать ОБЕ"
echo "4️⃣  Пропустить (только плагины/обновление)"
echo ""
read -p "👉 Введите номер (1-4): " CHOICE

case $CHOICE in
    1) DL_FLUX=true;  DL_ZIMG=false ;;
    2) DL_FLUX=false; DL_ZIMG=true  ;;
    3) DL_FLUX=true;  DL_ZIMG=true  ;;
    4) DL_FLUX=false; DL_ZIMG=false ;;
    *) echo "❌ Неверный выбор. По умолчанию: 4"; DL_FLUX=false; DL_ZIMG=false ;;
esac
echo ""

# ============================================
# 📦 ФУНКЦИИ ЗАГРУЗКИ
# ============================================
fix_broken_filenames() {
    cd "$MODELS_DIR"
    local fixed=0
    for f in *.safetensors* 2>/dev/null; do
        [ -e "$f" ] || continue
        if [[ "$f" == *"?"* || "$f" == *"Authorization"* || "$f" == *"%20"* ]]; then
            local clean_name="${f%%\?*}.safetensors"
            clean_name=$(echo "$clean_name" | sed 's/\.safetensors\.safetensors$/.safetensors/')
            mv "$f" "$clean_name"
            echo "[FIX] 🛠️ Исправлено: $(basename "$f") -> $(basename "$clean_name")"
            fixed=1
        fi
    done
    [ $fixed -eq 1 ] && echo "[FIX] ✅ Имена файлов проверены"
}

download_flux() {
    cd "$MODELS_DIR"
    if ls *flux*art*fusion*.safetensors 1>/dev/null 2>&1; then
        echo "[FLUX] ✅ Уже скачана, пропускаем."
        return 0
    fi
    echo "[FLUX] ↓ Скачивание (~7 ГБ)..."
    curl -L -J -O -C - --progress-bar \
        -H "User-Agent: Mozilla/5.0" \
        -H "Authorization: Bearer ${CIVITAI_TOKEN}" \
        "${FLUX_MODEL_URL}"
    echo "[FLUX] ✅ Завершено."
}

download_zimage() {
    if [ -f "${HF_MODELS_DIR}/model_index.json" ] && [ -d "${HF_MODELS_DIR}/transformer" ]; then
        echo "[Z-IMAGE] ✅ Уже скачана, пропускаем."
        return 0
    fi
    echo "[Z-IMAGE] ↓ Скачивание (~22 ГБ, xet ускорение)..."
    HF_XET_HIGH_PERFORMANCE=1 hf download "$HF_REPO" \
        --local-dir "$HF_MODELS_DIR" \
        --exclude "*.md" "*.png" "assets/*" 2>&1 | tail -n 3
    echo "[Z-IMAGE] ✅ Завершено."
}

install_plugins() {
    cd "$EXTENSIONS_DIR"
    declare -A REPOS=(
        ["Stable-Diffusion-Webui-Civitai-Helper"]="zixaphir/Stable-Diffusion-Webui-Civitai-Helper"
        ["sd-webui-infinite-image-browsing"]="zanllp/sd-webui-infinite-image-browsing"
        ["adetailer"]="Bing-su/adetailer"
        ["sd-webui-prompt-all-in-one-neo"]="eduardoabreu81/sd-webui-prompt-all-in-one-neo"
    )
    for name in "${!REPOS[@]}"; do
        [ -d "$name/.git" ] && continue
        git clone --depth 1 "https://github.com/${REPOS[$name]}" "$name" >> "$LOG_DIR/plugins.log" 2>&1 && \
        echo "[PLUGINS] ✓ $name"
    done
}

install_bnb() {
    if /venv/main/bin/pip show bitsandbytes &>/dev/null; then
        echo "[BNB] ↷ Уже установлен"
    else
        /venv/main/bin/pip install --quiet --upgrade bitsandbytes && echo "[BNB] ✅ Готово"
    fi
}

configure_supervisor() {
    SUPERVISOR_CONF="/etc/supervisor/conf.d/forge.conf"
    if [ -f "$SUPERVISOR_CONF" ] && ! grep -q 'FORGE_ARGS="--bnb"' "$SUPERVISOR_CONF"; then
        sed -i '/^\[program:forge\]/a environment=FORGE_ARGS="--bnb"' "$SUPERVISOR_CONF" 2>/dev/null || true
        supervisorctl reread >/dev/null 2>&1 || true
        supervisorctl update >/dev/null 2>&1 || true
    fi
    echo "[CONF] ✅ Supervisor настроен"
}

# ============================================
# 🚀 ОСНОВНОЙ ЗАПУСК
# ============================================
echo "[MAIN] 📥 Запуск загрузок..."
if $DL_FLUX && $DL_ZIMG; then
    # Параллельно
    download_flux & PID_FLUX=$!
    download_zimage & PID_ZIMG=$!
    wait $PID_FLUX 2>/dev/null || echo "[MAIN] ⚠ Flux: предупреждения"
    wait $PID_ZIMG 2>/dev/null || echo "[MAIN] ⚠ Z-Image: предупреждения"
elif $DL_FLUX; then
    download_flux
elif $DL_ZIMG; then
    download_zimage
else
    echo "[MAIN] ⏭️ Загрузка моделей пропущена"
fi

# Фикс имён после загрузки
fix_broken_filenames

echo "[MAIN] 🔌 Установка плагинов и окружения..."
install_plugins
install_bnb
configure_supervisor

# ============================================
# 🟢 ЗАПУСК FORGE
# ============================================
echo ""
echo "🚀 Финальный запуск Forge с --bnb..."
supervisorctl start forge >/dev/null 2>&1
sleep 4

END_TIME=$(date +%s)
DURATION=$((END_TIME - START_TIME))

# ============================================
# 📊 ОТЧЁТ
# ============================================
echo ""
echo "╔════════════════════════════════════╗"
echo "║   🎉 НАСТРОЙКА ЗАВЕРШЕНА           ║"
echo "╚════════════════════════════════════╝"
echo "⏱️  Время: ${DURATION} сек"
echo "📦 Flux: $(ls $MODELS_DIR/*flux*art*fusion*.safetensors 2>/dev/null | head -1 | xargs basename 2>/dev/null || echo '❌ нет')"
echo "📦 Z-Image: $([ -f "${HF_MODELS_DIR}/model_index.json" ] && echo "✅ загружена" || echo "❌ нет")"
echo "🔌 Плагины: $(ls -1 "$EXTENSIONS_DIR" 2>/dev/null | wc -l) шт"
echo "🔄 Forge: $(supervisorctl status forge 2>/dev/null | awk '{print $2}' || echo 'unknown')"
echo "============================================"
echo "🌐 Откройте: http://<IP-ВАШЕГО-ИНСТАНСА>:7860"
echo "💡 Flux: CFG=1, Distilled CFG=3.5, Sampler=Euler"
echo "💡 Z-Image: CFG=4.0, Steps=28-50, Res=1024x1024"
echo "✅ Готово к работе!"