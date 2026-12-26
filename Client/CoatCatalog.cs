using System.Collections.Generic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal static class CoatCatalog
    {
        // Template, renderer, submesh and native material. Unknown combinations stay untouched.
        internal static readonly Dictionary<string, Vector4> Bands = new()
        {
            [
                "57c5ac0824597754771e88a9|scope_30mm_march_tactical_3-24x42_LOD0|0|scope_30mm_march_tactical_3-24x42_LOD0"
            ] = new Vector4(0, 48, 80, 0),
            [
                "57c5ac0824597754771e88a9|scope_30mm_march_tactical_3-24x42_switch_LOD0|0|scope_30mm_march_tactical_3-24x42_LOD0"
            ] = new Vector4(0, 48, 80, 0),
            [
                "57c5ac0824597754771e88a9|scope_30mm_march_tactical_3-24x42_LOD1|0|scope_30mm_march_tactical_3-24x42_LOD1"
            ] = new Vector4(0, 66, 96, 0),
            [
                "5a37cb10c4a282329a73b4e7|scope_30mm_leupold_mark4_lr_6,5_20x50_switch_LOD0|0|scope_base_leupold_mark4_lr_t_6,5_20x50_LOD0"
            ] = new Vector4(0, 42, 77, 0),
            [
                "5a37cb10c4a282329a73b4e7|scope_30mm_leupold_mark4_lr_6,5_20x50_LOD0|0|scope_base_leupold_mark4_lr_t_6,5_20x50_LOD0"
            ] = new Vector4(0, 42, 77, 0),
            [
                "5aa66a9be5b5b0214e506e89|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD0|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5aa66a9be5b5b0214e506e89|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD1|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5aa66c72e5b5b00016327c93|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_multimount_34mm_LOD0|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_multimount_34mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5aa66c72e5b5b00016327c93|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD0|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5aa66c72e5b5b00016327c93|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD1|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5aa66c72e5b5b00016327c93|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_multimount_34mm_LOD1|0|mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_multimount_34mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5b2388675acfc4771e1be0be|scope_30mm_burris_fullfield_tac30_1_4x24_switch_LOD0|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0"
            ] = new Vector4(0, 30, 66, 0),
            [
                "5b2388675acfc4771e1be0be|scope_30mm_burris_fullfield_tac30_1_4x24_LOD1|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD1"
            ] = new Vector4(0, 30, 66, 0),
            [
                "5b2388675acfc4771e1be0be|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0"
            ] = new Vector4(0, 30, 66, 0),
            [
                "5b3b99475acfc432ff4dcbee|scope_30mm_eotech_vudu_1_6x24_LOD1|0|scope_30mm_eotech_vudu_1_6x24_LOD1"
            ] = new Vector4(0, 32, 64, 0),
            [
                "5b3b99475acfc432ff4dcbee|scope_30mm_eotech_vudu_1_6x24_LOD0|0|scope_30mm_eotech_vudu_1_6x24_LOD0"
            ] = new Vector4(0, 32, 64, 0),
            ["5b3b99475acfc432ff4dcbee|switch_LOD0|0|scope_30mm_eotech_vudu_1_6x24_LOD0"] =
                new Vector4(0, 32, 64, 0),
            [
                "5bfebc5e0db834001a6694e5|mount_m700_remington_integral_scope_mount_LOD1|0|mount_m700_remington_integral_scope_mount_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5bfebc5e0db834001a6694e5|mount_m700_remington_integral_scope_mount_LOD0|0|mount_m700_remington_integral_scope_mount_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5c86592b2e2216000e69e77c|mount_all_iea_kh_f_34mm_LOD1|0|mount_all_iea_kh_f_34mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5c86592b2e2216000e69e77c|mount_all_iea_kh_f_34mm_LOD0|0|mount_all_iea_kh_f_34mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5dff77c759400025ea5150cf|mount_all_utg_rings_25_4mm_LOD1|0|mount_all_utg_rings_25_4mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "5dff77c759400025ea5150cf|mount_all_utg_rings_25_4mm_LOD0|0|mount_all_utg_rings_25_4mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "61713cc4d8e3106d9806c109|mount_all_recknagel_era_tac_one_piece_mount_34mm_LOD1|0|mount_all_recknagel_era_tac_one_piece_mount_34mm_LOD1"
            ] = new Vector4(1, 54, 130, 0),
            [
                "61713cc4d8e3106d9806c109|mount_all_recknagel_era_tac_one_piece_mount_34mm_LOD0|0|mount_all_recknagel_era_tac_one_piece_mount_34mm_LOD0"
            ] = new Vector4(1, 54, 130, 0),
            [
                "617151c1d92c473c770214ab|scope_30mm_s&b_pm_ii_1_8x24_LOD1|0|scope_30mm_s&b_pm_ii_1_8x24_LOD1"
            ] = new Vector4(1, 62, 127, 0),
            [
                "617151c1d92c473c770214ab|scope_30mm_s&b_pm_ii_1_8x24_LOD0|0|scope_30mm_s&b_pm_ii_1_8x24_LOD0"
            ] = new Vector4(1, 62, 127, 0),
            [
                "617151c1d92c473c770214ab|scope_30mm_s&b_pm_ii_1_8x24_switch_LOD0|0|scope_30mm_s&b_pm_ii_1_8x24_LOD0"
            ] = new Vector4(1, 62, 127, 0),
            [
                "618ba27d9008e4636a67f61d|scope_30mm_razor_hd_gen_2_1_6x24_LOD0|0|scope_30mm_razor_hd_gen_2_1_6x24_LOD0"
            ] = new Vector4(2, 57, 125, 0),
            [
                "618ba27d9008e4636a67f61d|scope_30mm_razor_hd_gen_2_1_6x24_LOD1|0|scope_30mm_razor_hd_gen_2_1_6x24_LOD1"
            ] = new Vector4(2, 57, 125, 0),
            [
                "618ba27d9008e4636a67f61d|scope_30mm_razor_hd_gen_2_1_6x24_switch_LOD0|0|scope_30mm_razor_hd_gen_2_1_6x24_LOD0"
            ] = new Vector4(2, 57, 125, 0),
            [
                "62811f461d5df4475f46a332|mount_all_accuracy_international_ax50_scope_mount_34mm_LOD0|0|mount_all_accuracy_international_ax50_scope_mount_34mm_LOD0"
            ] = new Vector4(1, 80, 157, 0),
            [
                "62811f461d5df4475f46a332|mount_all_accuracy_international_ax50_scope_mount_34mm_LOD1|0|mount_all_accuracy_international_ax50_scope_mount_34mm_LOD1"
            ] = new Vector4(1, 80, 157, 0),
            [
                "6567e7681265c8a131069b0f|scope_30mm_sig_tango6t_1_6x24_switch_LOD0|0|scope_30mm_sig_tango6t_1_6x24_LOD0"
            ] = new Vector4(1, 49, 98, 0),
            [
                "6567e7681265c8a131069b0f|scope_30mm_sig_tango6t_1_6x24_LOD0|0|scope_30mm_sig_tango6t_1_6x24_LOD0"
            ] = new Vector4(1, 49, 98, 0),
            [
                "6567e7681265c8a131069b0f|scope_30mm_sig_tango6t_1_6x24_LOD1|0|scope_30mm_sig_tango6t_1_6x24_LOD1"
            ] = new Vector4(1, 49, 98, 0),
            [
                "6761759e7ee06333f108bf86|mount_all_leupold_ims_top_ring_cap_35mm_LOD0|0|mount_all_leupold_ims_35mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "6761759e7ee06333f108bf86|mount_all_leupold_ims_top_ring_cap_35mm_LOD1|0|mount_all_leupold_ims_35mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "6761759e7ee06333f108bf86|mount_all_leupold_ims_35mm_LOD1|0|mount_all_leupold_ims_35mm_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "6761759e7ee06333f108bf86|mount_all_leupold_ims_35mm_LOD0|0|mount_all_leupold_ims_35mm_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "686a04000000000000000401|scope_30mm_burris_fullfield_tac30_1_4x24_switch_LOD0|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0"
            ] = new Vector4(0, 30, 66, 0),
            [
                "686a04000000000000000401|scope_30mm_burris_fullfield_tac30_1_4x24_LOD1|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD1"
            ] = new Vector4(0, 30, 66, 0),
            [
                "686a04000000000000000401|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0|0|scope_30mm_burris_fullfield_tac30_1_4x24_LOD0"
            ] = new Vector4(0, 30, 66, 0),
            [
                "686a04000000000000000600|scope_30mm_sig_tango6t_1_6x24_switch_LOD0|0|scope_30mm_sig_tango6t_1_6x24_LOD0"
            ] = new Vector4(0, 33, 60, 0),
            [
                "686a04000000000000000600|scope_30mm_sig_tango6t_1_6x24_LOD0|0|scope_30mm_sig_tango6t_1_6x24_LOD0"
            ] = new Vector4(0, 33, 60, 0),
            [
                "686a04000000000000000600|scope_30mm_sig_tango6t_1_6x24_LOD1|0|scope_30mm_sig_tango6t_1_6x24_LOD1"
            ] = new Vector4(0, 33, 60, 0),
            [
                "686a04000000000000000706|mount_all_sig_alpha4_ultralight_30mm_LOD1|0|mount_all_sig_alpha4_ultralight_30mm_LOD1"
            ] = new Vector4(0, 39, 80, 0),
            [
                "686a04000000000000000706|mount_all_sig_alpha4_ultralight_30mm_LOD0|0|mount_all_sig_alpha4_ultralight_30mm_LOD0"
            ] = new Vector4(0, 39, 80, 0),
            [
                "68caacc7933990601c07f479|mount_all_arms_22_scope_rings_high_LOD1|0|mount_all_arms_22_scope_rings_high_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "68caacc7933990601c07f479|mount_all_arms_22_scope_rings_high_LOD0|0|mount_all_arms_22_scope_rings_high_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "68caace5f42a4476cf0be2b4|mount_base_arms_22_ring_cap_LOD0|0|mount_all_arms_22_scope_rings_high_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "68caace5f42a4476cf0be2b4|mount_base_arms_22_ring_cap_LOD1|0|mount_all_arms_22_scope_rings_high_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            ["68caacf7c8ac87b10507c5a9|mount_base_arms_22_trr_LOD0|0|mount_base_arms_22_trr_LOD0"] =
                new Vector4(0, 43, 85, 0),
            ["68caacf7c8ac87b10507c5a9|mount_base_arms_22_trr_LOD1|0|mount_base_arms_22_trr_LOD1"] =
                new Vector4(0, 43, 85, 0),
            [
                "68caad7f933990601c07f47c|scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36_LOD1|0|scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36_LOD1"
            ] = new Vector4(0, 46, 88, 0),
            [
                "68caad7f933990601c07f47c|switch_000_LOD0|0|scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36_LOD0"
            ] = new Vector4(0, 46, 88, 0),
            [
                "68caad7f933990601c07f47c|scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36_LOD0|0|scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36_LOD0"
            ] = new Vector4(0, 46, 88, 0),
            [
                "6a3ceaf01ac10a22850e295a|mount_all_howa_30mm_scope_mount_ring_LOD0|0|mount_all_howa_30mm_scope_mount_ring_LOD0"
            ] = new Vector4(0, 43, 85, 0),
            [
                "6a3ceaf01ac10a22850e295a|mount_all_howa_30mm_scope_mount_ring_LOD1|0|mount_all_howa_30mm_scope_mount_ring_LOD1"
            ] = new Vector4(0, 43, 85, 0),
            [
                "6a3ceaff7047a606b90f5321|scope_30mm_march_f_shorty_1_8x24_switch_LOD0|0|scope_30mm_march_f_shorty_1_8x24_LOD0"
            ] = new Vector4(0, 39, 76, 0),
            [
                "6a3ceaff7047a606b90f5321|scope_30mm_march_f_shorty_1_8x24_LOD1|0|scope_30mm_march_f_shorty_1_8x24_LOD1"
            ] = new Vector4(0, 39, 76, 0),
            [
                "6a3ceaff7047a606b90f5321|scope_30mm_march_f_shorty_1_8x24_LOD0|0|scope_30mm_march_f_shorty_1_8x24_LOD0"
            ] = new Vector4(0, 39, 76, 0),
        };
    }
}
