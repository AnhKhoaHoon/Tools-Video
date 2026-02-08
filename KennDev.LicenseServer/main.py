import uuid
import datetime
from fastapi import FastAPI, Depends, HTTPException, status
from sqlalchemy.orm import Session
from database import SessionLocal, engine
import models
import schemas

models.Base.metadata.create_all(bind=engine)

app = FastAPI()

# Dependency
def get_db():
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()

@app.post("/generate", response_model=schemas.LicenseBase)
def generate_key(key_data: schemas.LicenseCreate, db: Session = Depends(get_db)):
    # Simple UUID based key generation, can be more complex
    new_key_str = str(uuid.uuid4()).upper()
    
    expires_at = None
    if key_data.expires_days:
        expires_at = datetime.datetime.utcnow() + datetime.timedelta(days=key_data.expires_days)

    db_key = models.LicenseKey(key=new_key_str, expires_at=expires_at)
    db.add(db_key)
    db.commit()
    db.refresh(db_key)
    return {"key": db_key.key}

@app.post("/verify", response_model=schemas.LicenseResponse)
def verify_key(verify_data: schemas.LicenseVerify, db: Session = Depends(get_db)):
    db_key = db.query(models.LicenseKey).filter(models.LicenseKey.key == verify_data.key).first()
    
    if not db_key:
        return {"valid": False, "message": "Key not found"}
    
    if not db_key.is_active:
        return {"valid": False, "message": "Key is inactive"}
        
    if db_key.expires_at and db_key.expires_at < datetime.datetime.utcnow():
        return {"valid": False, "message": "Key expired"}

    # HWID Binding Logic
    if db_key.hwid:
        if db_key.hwid != verify_data.hwid:
             return {"valid": False, "message": "Key already bound to another device"}
    else:
        # First use, bind to this HWID
        db_key.hwid = verify_data.hwid
        db.commit()
    
    return {"valid": True, "message": "Valid key", "expires_at": db_key.expires_at}

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8000)
