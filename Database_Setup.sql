
-- =============================================================================
--  ORACLE FUNCTION #1
--  fxn_check_home_bank_exists
--  Input  : p_swift_code  VARCHAR2
--  Returns: NUMBER  → 1 (exists & authorized), 0 (not found or unauthorized)
-- =============================================================================
CREATE OR REPLACE FUNCTION fxn_check_home_bank_exists(p_swift_code IN VARCHAR2)
   RETURN NUMBER IS
   -- ********************************************************************************
   -- Create Date: 24/06/2026
   -- Author:      Md. Badruzzaman (Liton)
   -- Desig:       Senior Executive Officer(SEO)
   -- ********************************************************************************
   -- Variable Declarations
   v_count NUMBER := 0;
BEGIN
   SELECT COUNT(1)
     INTO v_count
     FROM bank_info b
    WHERE b.corp_swift = upper(TRIM(p_swift_code))
      AND b.auth_status_id = 'A';
   IF v_count > 0 THEN
      RETURN 1; -- Bank exists and authorized
   ELSE
      RETURN 0; -- Not found or unauthorized
   END IF;
EXCEPTION
   WHEN OTHERS THEN
      -- Log to Oracle alert log; surface as 0 so API returns 404 gracefully
      dbms_output.put_line('FXN_CHECK_HOME_BANK_EXISTS ERROR: ' || SQLERRM);
      RETURN 0;
END fxn_check_home_bank_exists;

/

CREATE OR REPLACE FUNCTION fxn_get_available_balance(p_account_number IN VARCHAR2)
   RETURN SYS_REFCURSOR IS
   -- ********************************************************************************
   -- Create Date: 24/06/2026
   -- Author:      Md. Badruzzaman (Liton)
   -- Desig:       Senior Executive Officer(SEO)
   -- ********************************************************************************
   -- Variable Declarations
   v_branch_id  VARCHAR2(6) := substr(p_account_number, 0, 4);
   v_account_no VARCHAR2(11) := substr(p_account_number, -11);
   v_cursor     SYS_REFCURSOR;
BEGIN
   OPEN v_cursor FOR
      SELECT x.available_balance, x.currency, x.account_status
        FROM (SELECT trans_lib.get_available_balance(d.branch_id,
                                                     d.account_number) AS available_balance,
                     ult_parameters.get_currency_sh_name(d.curr_id) AS currency,
                     client_ac.get_account_status(d.branch_id,
                                                  d.account_number) AS account_status
                FROM rtl_demand_ac_mast d
               WHERE d.branch_id = v_branch_id
                 AND d.account_number = v_account_no
              UNION ALL
              SELECT trans_lib.get_available_balance(t.branch_id,
                                                     t.account_number) AS available_balance,
                     ult_parameters.get_currency_sh_name(t.curr_id) AS currency,
                     client_ac.get_account_status(t.branch_id,
                                                  t.account_number) AS account_status
                FROM rtl_time_ac_mast t
               WHERE t.branch_id = v_branch_id
                 AND t.account_number = v_account_no
              UNION ALL
              SELECT trans_lib.get_available_balance(s.branch_id,
                                                     s.account_number) AS available_balance,
                     ult_parameters.get_currency_sh_name(s.curr_id) AS currency,
                     client_ac.get_account_status(s.branch_id,
                                                  s.account_number) AS account_status
                FROM rtl_scheme_ac_mast s
               WHERE s.branch_id = v_branch_id
                 AND s.account_number = v_account_no
              UNION ALL
              SELECT trans_lib.get_available_balance(m.branch_id,
                                                     m.account_no) AS available_balance,
                     ult_parameters.get_currency_sh_name(m.currency_id) AS currency,
                     client_ac.get_account_status(m.branch_id, m.account_no) AS account_status
                FROM cor_lon_ac_master m
               WHERE m.branch_id = v_branch_id
                 AND m.account_no = v_account_no) x;
   RETURN v_cursor;
EXCEPTION
   WHEN OTHERS THEN
      dbms_output.put_line('FXN_GET_AVAILABLE_BALANCE ERROR: ' || SQLERRM);
      -- Return empty cursor on any unexpected error
      OPEN v_cursor FOR
         SELECT NULL AS available_balance,
                NULL AS currency,
                NULL AS account_status
           FROM dual
          WHERE 1 = 0;
      RETURN v_cursor;
END fxn_get_available_balance;

