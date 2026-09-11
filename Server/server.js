// 서버 진입점 (pm2·npm start 용). pm2 fork 모드는 CJS 컨테이너에서 이 파일을 동적 import 하므로
// index.js 의 isMain 가드가 false 가 된다. 그래서 여기서 main() 을 직접 호출한다 (S3 F1).
// 이 파일로 실행하면 argv[1] 이 server.js 라 index.js 의 가드는 false 이고, 이중 기동은 없다.
import { main } from "./index.js";

main().catch(err => {
    console.error("서버 시작 실패:", err);
    process.exit(1);
});
