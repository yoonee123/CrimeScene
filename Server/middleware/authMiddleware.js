import jwt from 'jsonwebtoken';

const JWT_SECRET = process.env.JWT_SECRET || 'your_jwt_secret_key';

const authenticateToken = (req, res, next) => {
  const authHeader = req.headers['authorization'];
  const token = authHeader && authHeader.split(' ')[1];

  if (!token) {
    console.log('🔒 [인증 실패] 토큰이 존재하지 않습니다.');
    return res.status(401).json({ success: false, message: '인증 토큰이 필요합니다.' });
  }

  jwt.verify(token, JWT_SECRET, (err, decoded) => {
    if (err) {
      console.log('🔒 [인증 실패] 유효하지 않거나 만료된 토큰입니다.');
      return res.status(403).json({ success: false, message: '유효하지 않은 토큰입니다.' });
    }

    req.user = decoded; // { userId, username, saveId, isGuest }
    
    // 🔑 세션 확인용 콘솔 로그
    const saveIdDisplay = req.user.saveId ?? (req.user.isGuest ? '게스트(None)' : 'None');
    console.log(`🔑 [세션 확인] 유저 ID: ${req.user.userId} (${req.user.username}) | Save ID: ${saveIdDisplay}`);
    
    next();
  });
};

export default authenticateToken;