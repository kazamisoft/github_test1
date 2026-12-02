# Pretendard 글꼴 넣는 곳

이 폴더에 Pretendard **TTF** 파일을 넣으면 빌드 출력의 `Fonts\` 폴더로 복사되고,
PC에 Pretendard가 설치돼 있지 않아도 다이얼로그가 Pretendard로 표시됩니다.

필요한 파일 (Pretendard 배포본의 `public/static/alternative/` 폴더):

- `Pretendard-Regular.ttf`
- `Pretendard-Bold.ttf`

주의
- GDI+는 CFF 기반 `.otf`를 읽지 못합니다. 반드시 `.ttf`를 사용하세요.
- Pretendard는 SIL Open Font License 1.1입니다. 배포할 때 라이선스 파일(`LICENSE.txt`)을 함께 넣으세요.
- 글꼴을 찾는 순서: PC에 설치된 Pretendard → 이 폴더의 TTF → 맑은 고딕.
