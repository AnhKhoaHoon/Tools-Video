@echo off
echo ===============================================
echo   VIDEO STUDIO PRO - CAI DAT AI DEPENDENCIES
echo ===============================================
echo.

echo [1/6] Kiem tra Python...
python --version
if errorlevel 1 (
    echo LOI: Chua cai dat Python!
    echo Vui long tai Python tu https://python.org
    pause
    exit /b 1
)

echo.
echo [2/6] Nang cap pip...
python -m pip install --upgrade pip

echo.
echo [3/6] Cai dat Edge-TTS (Text-to-Speech)...
pip install edge-tts

echo.
echo [4/6] Cai dat OpenAI Whisper (Speech-to-Text)...
pip install openai-whisper

echo.
echo [5/6] Cai dat OpenCV va SceneDetect...
pip install opencv-python numpy scenedetect[opencv]

echo.
echo [6/6] Cai dat MoviePy...
pip install moviepy

echo.
echo ===============================================
echo   HOAN THANH CAI DAT!
echo ===============================================
echo.
echo Cac tinh nang AI da san sang:
echo   - Text-to-Speech (Edge TTS)
echo   - Speech-to-Text (Whisper)
echo   - Scene Detection
echo   - Video Processing
echo.
echo Neu muon cai them Face Detection, chay:
echo   pip install deepface mediapipe
echo.
pause
