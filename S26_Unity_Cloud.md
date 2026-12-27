# S26에서 Unity판 APK 빌드하기

Unity 6000.0.84f1과 URP 17.0.4를 사용한다. 신규 설치 기본 편성은 초기 1001F 8량이다. 첫 화면에서 1891F 4량도 고를 수 있다.

## S26에서 1.7.0 업데이트

기존 저장소가 연결되어 있으면 휴대폰 다운로드 폴더에 Asakusa_Update_170.zip을 저장한다. Termux에서 다음을 실행한다.

```bash
unzip -oq "$HOME/storage/downloads/Asakusa_Update_170.zip" -d "$HOME/keikyu-170" &&
bash "$HOME/keikyu-170/Asakusa1001Unity/PhoneUpdate170/update-170.sh"
```

전체 프로젝트 Asakusa_1001F_Unity6_URP.zip에도 같은 경로의 스크립트가 들어 있다. 전체 ZIP을 받았다면 위 첫 줄의 파일 이름만 Asakusa_1001F_Unity6_URP.zip으로 바꾼다. 출력된 커밋 번호를 Unity Cloud에서 선택해 Android APK 빌드를 시작한다. 저장소를 처음 만드는 경우 전체 ZIP의 Asakusa1001Unity/phone-upload.sh를 사용한다.

업데이트는 기존 비공개 저장소 aty1123/asakusa-1891-unity의 main을 임시 폴더로 읽는다. 변경 파일이 충돌하면 원격에 올리기 전에 멈춘다. 원본 RailSim 자산을 포함한 저장소를 공개하지 말고 기존 비공개 설정을 유지한다.

## 2. Unity가 해당 저장소를 읽도록 연결하기

1. Chrome에서 https://cloud.unity.com 을 열어 Unity ID로 로그인한다. 조직을 선택하고 프로젝트를 선택하거나 새로 만든다.
2. Development → Build Automation → Configurations → Get started로 들어간다. Source control에서 Manual setup → Git을 선택한다.
3. 스크립트 마지막에 출력된 git@github.com 주소를 입력한다. Unity가 표시한 SSH 공개키를 복사한다.
4. 스크립트가 출력한 GitHub 저장소의 Settings → Deploy keys에서 Add deploy key를 누른다. 이름을 Unity Build로 지정하고 공개키를 붙여 넣는다. 읽기 권한만으로 수동 빌드를 할 수 있다.
5. Unity 화면으로 돌아가 Save를 누른다.

## 3. Android APK 생성하기

Configurations에서 Android 대상을 추가한다. 브랜치는 main, Unity 버전은 Auto detect 또는 6000.0.84f1이다. 스크립트로 올리면 저장소 최상위에 Assets와 ProjectSettings가 있으므로 Project subfolder는 비워 둔다. 프로젝트의 시작 씬은 Assets/Asakusa.unity이다.

Android App Bundle 옵션이 보이면 해제하고 APK를 선택한다. 테스트 설치용 Credentials는 Auto-generated debug keystore를 선택한다. 설정을 저장한 다음 Build를 누른다. 실행 시간이 제공량을 넘는 경우의 조건은 Unity Dashboard에 표시된 DevOps 플랜에서 확인할 수 있다.

성공한 빌드의 Build history → ⋯ → Download .ZIP file을 누른 후 안의 APK를 열어 설치한다. Unity판의 패키지는 kr.aty.asakusa1001.unity다. 이 ZIP을 만드는 환경에서는 Unity Editor 클라우드 빌드를 실행하지 않았다.

## 공식 문서

- https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
- https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-android-application
- https://docs.unity.com/en-us/build-automation/check-build-results/overview
