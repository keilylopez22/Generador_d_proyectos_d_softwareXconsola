# main.py — generado por Shingeki_nK
from fastapi import FastAPI

app = FastAPI(title="MiApp", version="1.0")


@app.get("/")\
def root():
    return {"message": "Hola desde MiApp"}


if __name__ == "__main__":
    import uvicorn
    uvicorn.run("main:app", host="0.0.0.0", port=8000, reload=True)
