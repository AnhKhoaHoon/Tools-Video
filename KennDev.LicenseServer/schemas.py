from pydantic import BaseModel
from typing import Optional
from datetime import datetime

class LicenseBase(BaseModel):
    key: str

class LicenseCreate(LicenseBase):
    expires_days: Optional[int] = 365

class LicenseVerify(BaseModel):
    key: str
    hwid: str

class LicenseResponse(BaseModel):
    valid: bool
    message: str
    expires_at: Optional[datetime] = None
