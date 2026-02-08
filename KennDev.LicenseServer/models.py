from sqlalchemy import Boolean, Column, Integer, String, DateTime
from database import Base
import datetime

class LicenseKey(Base):
    __tablename__ = "license_keys"

    id = Column(Integer, primary_key=True, index=True)
    key = Column(String, unique=True, index=True)
    is_active = Column(Boolean, default=True)
    hwid = Column(String, nullable=True) # Hardware ID for binding
    created_at = Column(DateTime, default=datetime.datetime.utcnow)
    expires_at = Column(DateTime, nullable=True)
