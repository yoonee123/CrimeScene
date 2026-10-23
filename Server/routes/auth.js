//로그인 / 회원가입 / 아이디찾기    
// 로그인 성공 시 유저에게 save_id와 current_room_id가 포함된 JWT 토큰 및 응답을 발급해 줍니다.

import express from 'express';
import bcrypt from 'bcryptjs';
import jwt from 'jsonwebtoken';
import crypto from 'crypto';

const router = express.Router();
const JWT_SECRET = process.env.JWT_SECRET || 'your_jwt_secret_key';

export default function createAuthRouter(pool) {
    // [1] 회원가입 API (POST /api/auth/register)
    router.post('/register', async (req, res, next) => {
        const reqId = `REG_${Date.now().toString().slice(-4)}`;
        console.log(`\n--- [${reqId}] 회원가입 요청 시작 ---`);
        console.time(`[${reqId}] 전체 처리 시간`);

        const { username, password, nickname, real_name, phone_number } = req.body;

        if (!username || !password || !nickname || !real_name || !phone_number) {
            console.log(`[${reqId}] 실패: 필수 입력 값 누락`);
            return res.status(400).json({ success: false, message: '모든 필수 항목을 입력해주세요.' });
        }

        try {
            // 1. 중복 확인
            console.time(`[${reqId}] DB 아이디 중복 조회`);
            const [existingUser] = await pool.query('SELECT user_id FROM users WHERE username = ?', [username]);
            console.timeEnd(`[${reqId}] DB 아이디 중복 조회`);

            if (existingUser.length > 0) {
                console.log(`[${reqId}] 중복: 아이디 이미 존재`);
                return res.status(409).json({ success: false, message: '이미 존재하는 아이디입니다.' });
            }

            console.time(`[${reqId}] DB 전화번호 중복 조회`);
            const [existingPhone] = await pool.query('SELECT user_id FROM users WHERE phone_number = ?', [phone_number]);
            console.timeEnd(`[${reqId}] DB 전화번호 중복 조회`);

            if (existingPhone.length > 0) {
                console.log(`[${reqId}] 중복: 전화번호 이미 존재`);
                return res.status(409).json({ success: false, message: '이미 가입된 전화번호입니다.' });
            }

            // 2. 비밀번호 해싱 및 ID 생성
            console.time(`[${reqId}] bcrypt 비밀번호 해싱`);
            const hashedPassword = await bcrypt.hash(password, 10);
            console.timeEnd(`[${reqId}] bcrypt 비밀번호 해싱`);

            const randomUserId = `usr_${crypto.randomUUID()}`;

            // 3. DB 저장
            console.time(`[${reqId}] DB INSERT 실행`);
            await pool.query(
                'INSERT INTO users (user_id, username, password_hash, nickname, real_name, phone_number) VALUES (?, ?, ?, ?, ?, ?)',
                [randomUserId, username, hashedPassword, nickname, real_name, phone_number]
            );
            console.timeEnd(`[${reqId}] DB INSERT 실행`);

            console.timeEnd(`[${reqId}] 전체 처리 시간`);
            console.log(`--- [${reqId}] 회원가입 처리 성공 ---\n`);

            res.status(201).json({ success: true, message: '회원가입이 완료되었습니다.' });
        } catch (error) {
            console.timeEnd(`[${reqId}] 전체 처리 시간`);
            console.error(`[${reqId}] 회원가입 에러 발생:`, error);
            next(error);
        }
    });

    // [2] 로그인 API (POST /api/auth/login)
    router.post('/login', async (req, res, next) => {
        const reqId = `LOG_${Date.now().toString().slice(-4)}`;
        console.log(`\n--- [${reqId}] 로그인 요청 시작 ---`);
        console.time(`[${reqId}] 전체 처리 시간`);

        const { username, password } = req.body;

        if (!username || !password) {
            console.log(`[${reqId}] 실패: 필수 입력 값 누락`);
            return res.status(400).json({ success: false, message: '아이디와 비밀번호를 입력해주세요.' });
        }

        try {
            // 1. 유저 조회
            console.time(`[${reqId}] DB 유저 조회`);
            const [users] = await pool.query('SELECT * FROM users WHERE username = ?', [username]);
            console.timeEnd(`[${reqId}] DB 유저 조회`);

            if (users.length === 0) {
                console.log(`[${reqId}] 실패: 존재하지 않는 유저`);
                return res.status(401).json({ success: false, message: '존재하지 않는 아이디입니다.' });
            }

            const user = users[0];

            // 2. 비밀번호 비교
            console.time(`[${reqId}] bcrypt 비밀번호 검증`);
            const isMatch = await bcrypt.compare(password, user.password_hash);
            console.timeEnd(`[${reqId}] bcrypt 비밀번호 검증`);

            if (!isMatch) {
                console.log(`[${reqId}] 실패: 비밀번호 불일치`);
                return res.status(401).json({ success: false, message: '비밀번호가 일치하지 않습니다.' });
            }

            // 💛 3. 유저 세션(save_id) 및 마지막 방 위치(current_room_id) 조회 및 생성 로직
            console.time(`[${reqId}] savelogs 세션 조회/생성`);
            let [saveLogs] = await pool.query(
                'SELECT save_id, current_room_id FROM savelogs WHERE user_id = ? ORDER BY updated_at DESC LIMIT 1',
                [user.user_id]
            );

            let saveId;
            let currentRoomId;

            if (saveLogs.length === 0) {
                console.log(`[${reqId}] 👤 [${user.username}] 실행 기록(세션) 없음 -> 오프닝부터 시작하도록 신규 savelogs 레코드 INSERT`);
                
                // 💡 [요구사항 반영] 기록이 없을 경우 첫 시작을 'opening' (또는 오프닝 구역 식별자)으로 설정
                const defaultOpeningRoom = 'opening'; 
                const [insertResult] = await pool.query(
                    'INSERT INTO savelogs (user_id, current_room_id, inventory_items) VALUES (?, ?, ?)',
                    [user.user_id, defaultOpeningRoom, JSON.stringify([])]
                );
                
                saveId = insertResult.insertId;
                currentRoomId = defaultOpeningRoom;
                console.log(`[${reqId}] ✅ [${user.username}] 신규 세션 생성 완료! (새로 발급된 save_id: ${saveId}, 초기 위치: ${currentRoomId})`);
            } else {
                saveId = saveLogs[0].save_id;
                currentRoomId = saveLogs[0].current_room_id || 'opening';
                console.log(`[${reqId}] ℹ️ [${user.username}] 기존 세션 조회 완료 (기존 save_id: ${saveId}, 마지막 위치: ${currentRoomId})`);
            }
            console.timeEnd(`[${reqId}] savelogs 세션 조회/생성`);

            // 💛 4. JWT 발급 (saveId 포함)
            console.time(`[${reqId}] JWT 토큰 생성`);
            const token = jwt.sign(
                { userId: user.user_id, username: user.username, saveId: saveId },
                JWT_SECRET,
                { expiresIn: '24h' }
            );
            console.timeEnd(`[${reqId}] JWT 토큰 생성`);

            // 5. 로그인 시간 업데이트
            console.time(`[${reqId}] DB 로그인 시간 UPDATE`);
            await pool.query('UPDATE users SET last_login_at = NOW() WHERE user_id = ?', [user.user_id]);
            console.timeEnd(`[${reqId}] DB 로그인 시간 UPDATE`);

            console.timeEnd(`[${reqId}] 전체 처리 시간`);
            console.log(`--- [${reqId}] 로그인 처리 성공 ---\n`);

            res.json({
                success: true,
                token: token,
                save_id: saveId,
                current_room_id: currentRoomId, // 💛 유니티에서 이 값을 받아 오프닝 또는 마지막 방으로 분기
                user: {
                    user_id: user.user_id,
                    username: user.username,
                    nickname: user.nickname,
                    real_name: user.real_name,
                    phone_number: user.phone_number
                }
            });
        } catch (error) {
            console.timeEnd(`[${reqId}] 전체 처리 시간`);
            console.error(`[${reqId}] 로그인 에러 발생:`, error);
            next(error);
        }
    });

    // [3] 아이디 찾기 API (POST /api/auth/find-id)
    router.post('/find-id', async (req, res) => {
        const { real_name, phone_number } = req.body;

        if (!real_name || !phone_number) {
            return res.status(400).json({ 
                success: false, 
                message: '이름과 전화번호를 모두 입력해주세요.',
                username: ""
            });
        }

        try {
            const [users] = await pool.query(
                'SELECT username FROM users WHERE real_name = ? AND phone_number = ?',
                [real_name, phone_number]
            );

            if (users.length === 0) {
                return res.status(404).json({ 
                    success: false, 
                    message: '일치하는 사용자 정보를 찾을 수 없습니다.',
                    username: ""
                });
            }

            return res.status(200).json({
                success: true,
                message: '아이디를 성공적으로 찾았습니다.',
                username: users[0].username
            });
        } catch (error) {
            console.error('[Find ID Error]', error);
            return res.status(500).json({ 
                success: false, 
                message: '서버 내부 오류가 발생했습니다.',
                username: ""
            });
        }
    });

    // [4] 비밀번호 재설정 API (POST /api/auth/reset-password)
    router.post('/reset-password', async (req, res) => {
        const { username, real_name, phone_number, new_password } = req.body;

        if (!username || !real_name || !phone_number || !new_password) {
            return res.status(400).json({ 
                success: false, 
                message: '모든 필드를 입력해주세요.' 
            });
        }

        try {
            // 유저 정보 검증 (아이디 + 이름 + 전화번호 일치 여부)
            const [users] = await pool.query(
                'SELECT user_id FROM users WHERE real_name = ? AND username = ? AND phone_number = ?',
                [real_name, username, phone_number]
            );

            if (users.length === 0) {
                return res.status(404).json({ 
                    success: false, 
                    message: '입력하신 정보와 일치하는 계정이 없습니다.' 
                });
            }

            // 새 비밀번호 해싱 및 DB 업데이트
            const hashedPassword = await bcrypt.hash(new_password, 10);
            await pool.query(
                'UPDATE users SET password_hash = ? WHERE user_id = ?',
                [hashedPassword, users[0].user_id]
            );

            return res.status(200).json({ 
                success: true, 
                message: '비밀번호가 성공적으로 변경되었습니다.' 
            });
        } catch (error) {
            console.error('[Reset Password Error]', error);
            return res.status(500).json({ 
                success: false, 
                message: '서버 내부 오류가 발생했습니다.' 
            });
        }
    });

    // [5] 게스트 로그인 API (POST /api/auth/guest-login)
    router.post('/guest-login', (req, res) => {
        const reqId = `GST_${Date.now().toString().slice(-4)}`;
        console.log(`\n--- [${reqId}] 게스트 로그인 요청 ---`);

        const guestUserId = `guest_${crypto.randomUUID().slice(0, 8)}`;

        const token = jwt.sign(
            { userId: guestUserId, username: 'Guest', saveId: null, isGuest: true },
            JWT_SECRET,
            { expiresIn: '24h' }
        );

        console.log(`[${reqId}] ✅ 임시 게스트 토큰 발급 완료 (userId: ${guestUserId})`);
        console.log(`--- [${reqId}] 게스트 로그인 처리 성공 ---\n`);

        res.status(200).json({
            success: true,
            isGuest: true,
            token: token,
            save_id: null,
            current_room_id: 'opening', // 💡 [요구사항 반영] 게스트 접속 시에도 항상 오프닝부터 시작하도록 설정
            user: {
                user_id: guestUserId,
                username: 'Guest',
                nickname: '게스트',
                isGuest: true
            }
        });
    });

    return router;
}