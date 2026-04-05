
```plain title:Совершенно_точно_не_секретный_АПИ_токен:
civit 2dda2708bca5687c194361dd7a5e6682
hf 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
```


https://civitai.com/models/24350/perfectdeliberate //база
https://civitai.com/models/1520969/flux-art-fusion-v10-fp8-nf4-aio

https://github.com/zixaphir/Stable-Diffusion-Webui-Civitai-Helper.git
https://github.com/zanllp/sd-webui-infinite-image-browsing.git
https://github.com/Bing-su/adetailer
https://github.com/eduardoabreu81/sd-webui-prompt-all-in-one-neo.git


Для флюкс:

```
pip install bitsandbytes
export FORGE_ARGS="--bnb"
supervisorctl restart forge
```

export FORGE_ARGS="--disable-sage"
supervisorctl restart forge


mkdir -p /workspace/stable-diffusion-webui-forge/models/Stable-diffusion/

curl -L -o "/workspace/stable-diffusion-webui-forge/models/Stable-diffusion/model.safetensors" \
  "https://civitai.com/api/download/models/2618128?type=Model&format=SafeTensor&size=pruned&fp=fp16&token=2dda2708bca5687c194361dd7a5e6682"
  
https://civitai.com/models/1929247/flux1-krea-dev-clip-vae-fp8-single-file