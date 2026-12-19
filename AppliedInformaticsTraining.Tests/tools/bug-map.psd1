@{
    # TC -> bug in docs/BUGS.md
    Bugs = @{
        'TC-AUTH-014'  = 'BUG-001'
        'TC-SUB-011'   = 'BUG-002'
        'TC-QB-006'    = 'BUG-003'
        'TC-QB-015'    = 'BUG-004'
        'TC-EXCFG-010' = 'BUG-005'
        'TC-E2E-001'   = 'BUG-005'
        'TC-APV-012'   = 'BUG-006'
        'TC-EXM-018'   = 'BUG-007'
        'TC-SEC-008'   = 'BUG-007'
        'TC-PB-008'    = 'BUG-008'
        'TC-PB-010'    = 'BUG-009'
        'TC-AI-009'    = 'BUG-010'
        'TC-SEC-007'   = 'BUG-011'
        'TC-SEC-009'   = 'BUG-012'
        'TC-UI-001'    = 'BUG-013'
        'TC-EXM-004'   = 'BUG-014'
        'TC-EXM-005'   = 'BUG-014'
        'TC-PB-015'    = 'BUG-014'
        'TC-SOL-007'   = 'BUG-014'
        'TC-LOCK-002'  = 'BUG-014'
        'TC-E2E-002'   = 'BUG-014'
    }
    # [Giả định] test cases whose assumption the code does not follow: not a Fail, the team decides.
    NeedsConfirmation = @{
        'TC-EXCFG-005' = 'Form không có ô "số câu của đề": số câu = tổng ma trận, nên không thể lệch. Giả định 4 không áp dụng được như mô tả.'
        'TC-PB-016'    = 'Nộp lại khi chưa chấm: giữ bản mới nhất nhưng file cũ bị xoá, không có lịch sử bản cũ (giả định 8). Nộp lại khi đã chấm: bị chặn đúng.'
    }
}
