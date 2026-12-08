using System.Collections.Generic;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// NCS_Fade.wav (Alan Walker - Fade, 90.00 BPM, 4:24) 4레일 채보 라이브러리.
    /// - Easy   : 기존 Normal 승격 (618노트, 경쾌한 스탠다드 리듬)
    /// - Normal : 기존 Hard 승격 (829노트, 빠른 8분음표 + 동시타)
    /// - Hard   : 리듬게임 숙련자 전용 전 비트 + 16분음표 스트림 프로 채보 (~1,300+노트)
    /// </summary>
    public static class FadeBeatmapLibrary
    {
        public const float FadeBpm = 90.0f;

        public static List<NoteData> BuildEasyNotes()
        {
            var notes = new List<NoteData>(618)
            {
                new NoteData(3.667, 2), new NoteData(4, 1), new NoteData(4.667, 3), new NoteData(5.333, 0),
                new NoteData(6, 2), new NoteData(6.667, 1), new NoteData(7.333, 2), new NoteData(8, 0),
                new NoteData(8.667, 2), new NoteData(9.333, 1), new NoteData(10, 3), new NoteData(10.667, 0),
                new NoteData(11.333, 2), new NoteData(12, 1), new NoteData(12.667, 2), new NoteData(13.333, 1),
                new NoteData(14, 2), new NoteData(14.667, 0), new NoteData(15.333, 3), new NoteData(16, 1),
                new NoteData(16.667, 2), new NoteData(17.333, 1), new NoteData(18, 3), new NoteData(18.667, 0),
                new NoteData(19.333, 2), new NoteData(20, 1), new NoteData(20.667, 3), new NoteData(21.333, 0),
                new NoteData(22, 2), new NoteData(22.333, 1), new NoteData(22.667, 3), new NoteData(23.333, 1),
                new NoteData(23.667, 2), new NoteData(24, 1), new NoteData(24.667, 3), new NoteData(25, 1),
                new NoteData(25.333, 2), new NoteData(26, 1), new NoteData(26.333, 2), new NoteData(26.667, 1),
                new NoteData(27.333, 3), new NoteData(27.667, 1), new NoteData(28, 2), new NoteData(28.667, 1),
                new NoteData(29, 2), new NoteData(29.333, 0), new NoteData(30, 2), new NoteData(30.333, 1),
                new NoteData(30.667, 3), new NoteData(31.333, 1), new NoteData(31.667, 2), new NoteData(32, 1),
                new NoteData(32.667, 2), new NoteData(33, 1), new NoteData(33.333, 3), new NoteData(34, 1),
                new NoteData(34.333, 2), new NoteData(34.667, 0), new NoteData(35.333, 2), new NoteData(35.667, 1),
                new NoteData(36, 2), new NoteData(36.667, 1), new NoteData(37, 2), new NoteData(37.333, 1),
                new NoteData(38, 2), new NoteData(38.333, 1), new NoteData(38.667, 2), new NoteData(39.333, 1),
                new NoteData(39.667, 2), new NoteData(40, 0), new NoteData(40.667, 2), new NoteData(41, 1),
                new NoteData(41.333, 3), new NoteData(42, 0), new NoteData(42.333, 2), new NoteData(42.667, 0),
                new NoteData(43.333, 3), new NoteData(43.667, 0), new NoteData(44, 2), new NoteData(44.667, 0),
                new NoteData(45, 3), new NoteData(45.333, 0), new NoteData(46, 3), new NoteData(46.333, 0),
                new NoteData(46.667, 3), new NoteData(47.333, 1), new NoteData(47.667, 3), new NoteData(48, 0),
                new NoteData(48.667, 2), new NoteData(49, 0), new NoteData(49.333, 2), new NoteData(50, 0),
                new NoteData(50.333, 3), new NoteData(50.667, 0), new NoteData(51.333, 3), new NoteData(51.667, 0),
                new NoteData(52, 3), new NoteData(52.667, 1), new NoteData(53, 3), new NoteData(53.333, 0),
                new NoteData(54, 3), new NoteData(54.333, 0), new NoteData(54.667, 2), new NoteData(55.333, 1),
                new NoteData(55.667, 3), new NoteData(56, 1), new NoteData(56.667, 3), new NoteData(57, 0),
                new NoteData(57.333, 3), new NoteData(58, 1), new NoteData(58.333, 3), new NoteData(58.667, 1),
                new NoteData(59.333, 3), new NoteData(59.667, 0), new NoteData(60, 3), new NoteData(60.667, 0),
                new NoteData(61, 3), new NoteData(61.333, 0), new NoteData(62, 3), new NoteData(62.333, 0),
                new NoteData(62.667, 3), new NoteData(63.333, 0), new NoteData(63.667, 3), new NoteData(64, 0),
                new NoteData(64.667, 3), new NoteData(65, 0), new NoteData(65.333, 3), new NoteData(66, 0),
                new NoteData(66.333, 3), new NoteData(66.667, 1), new NoteData(67.333, 3), new NoteData(67.667, 0),
                new NoteData(68, 3), new NoteData(68.667, 0), new NoteData(69, 3), new NoteData(69.333, 1),
                new NoteData(70, 3), new NoteData(70.667, 0), new NoteData(71.333, 3), new NoteData(72, 0),
                new NoteData(72.667, 3), new NoteData(73.333, 0), new NoteData(74, 3), new NoteData(74.667, 0),
                new NoteData(75.333, 3), new NoteData(76, 0), new NoteData(77.333, 2), new NoteData(77.667, 1),
                new NoteData(78, 2), new NoteData(78.333, 0), new NoteData(78.667, 3), new NoteData(79, 1),
                new NoteData(79.333, 3), new NoteData(79.667, 0), new NoteData(79.667, 3), new NoteData(80, 0),
                new NoteData(80, 3), new NoteData(80.333, 0), new NoteData(80.667, 3), new NoteData(81, 0),
                new NoteData(81.333, 3), new NoteData(81.667, 0), new NoteData(82, 3), new NoteData(82.333, 0),
                new NoteData(82.667, 3), new NoteData(83, 0), new NoteData(83.333, 3), new NoteData(83.667, 0),
                new NoteData(84, 3), new NoteData(84.333, 0), new NoteData(84.667, 3), new NoteData(85, 0),
                new NoteData(85.333, 0), new NoteData(85.333, 3), new NoteData(85.667, 0), new NoteData(86, 3),
                new NoteData(86.333, 0), new NoteData(86.667, 2), new NoteData(87, 0), new NoteData(87.333, 3),
                new NoteData(87.667, 0), new NoteData(88, 3), new NoteData(88.333, 0), new NoteData(88.667, 3),
                new NoteData(89, 0), new NoteData(89.333, 3), new NoteData(89.667, 0), new NoteData(90, 3),
                new NoteData(90.333, 0), new NoteData(90.667, 2), new NoteData(91, 0), new NoteData(91.333, 3),
                new NoteData(91.667, 0), new NoteData(92, 3), new NoteData(92.333, 0), new NoteData(92.667, 3),
                new NoteData(93, 0), new NoteData(93.333, 3), new NoteData(93.667, 0), new NoteData(94, 3),
                new NoteData(94.333, 0), new NoteData(94.667, 3), new NoteData(95, 0), new NoteData(95.333, 3),
                new NoteData(95.667, 0), new NoteData(96, 1), new NoteData(96, 2), new NoteData(96.333, 0),
                new NoteData(96.667, 3), new NoteData(97, 0), new NoteData(97.333, 3), new NoteData(97.667, 0),
                new NoteData(98, 3), new NoteData(98.333, 0), new NoteData(98.667, 3), new NoteData(99, 0),
                new NoteData(99.333, 3), new NoteData(100, 1), new NoteData(100.667, 3), new NoteData(101, 0),
                new NoteData(101.333, 3), new NoteData(101.667, 1), new NoteData(102, 3), new NoteData(102.333, 0),
                new NoteData(102.667, 2), new NoteData(103, 1), new NoteData(103.333, 3), new NoteData(103.667, 0),
                new NoteData(104, 3), new NoteData(104.333, 1), new NoteData(104.667, 3), new NoteData(105, 0),
                new NoteData(105.333, 3), new NoteData(105.667, 1), new NoteData(106, 3), new NoteData(106.333, 0),
                new NoteData(106.667, 1), new NoteData(106.667, 2), new NoteData(107, 0), new NoteData(107.333, 3),
                new NoteData(107.667, 0), new NoteData(108, 2), new NoteData(108.333, 0), new NoteData(108.667, 3),
                new NoteData(109, 0), new NoteData(109.333, 3), new NoteData(109.667, 1), new NoteData(110, 3),
                new NoteData(110.333, 0), new NoteData(110.667, 3), new NoteData(111, 1), new NoteData(111.333, 3),
                new NoteData(111.667, 0), new NoteData(112, 2), new NoteData(112.333, 0), new NoteData(112.667, 3),
                new NoteData(113, 1), new NoteData(113.333, 3), new NoteData(113.667, 0), new NoteData(114, 3),
                new NoteData(114.333, 1), new NoteData(114.667, 3), new NoteData(115, 0), new NoteData(115.333, 3),
                new NoteData(115.667, 1), new NoteData(116, 3), new NoteData(116.333, 0), new NoteData(116.667, 3),
                new NoteData(117, 0), new NoteData(117.333, 1), new NoteData(117.333, 2), new NoteData(117.667, 0),
                new NoteData(118, 3), new NoteData(118.333, 1), new NoteData(118.667, 2), new NoteData(119, 0),
                new NoteData(119.333, 3), new NoteData(119.667, 0), new NoteData(120, 3), new NoteData(120.333, 0),
                new NoteData(120.667, 3), new NoteData(121, 0), new NoteData(121.333, 3), new NoteData(121.667, 1),
                new NoteData(122, 3), new NoteData(122.333, 0), new NoteData(122.667, 2), new NoteData(123.333, 1),
                new NoteData(124, 3), new NoteData(124.667, 1), new NoteData(125.333, 3), new NoteData(126, 1),
                new NoteData(126.667, 2), new NoteData(127.333, 1), new NoteData(128, 2), new NoteData(128.667, 1),
                new NoteData(129.333, 3), new NoteData(130, 0), new NoteData(130.667, 2), new NoteData(131.333, 1),
                new NoteData(132, 2), new NoteData(132.667, 1), new NoteData(133.333, 2), new NoteData(134, 1),
                new NoteData(134.667, 2), new NoteData(135.333, 1), new NoteData(136, 3), new NoteData(136.667, 0),
                new NoteData(137.333, 2), new NoteData(138, 1), new NoteData(138.667, 3), new NoteData(139.333, 0),
                new NoteData(139.667, 3), new NoteData(140, 0), new NoteData(140.667, 3), new NoteData(141, 0),
                new NoteData(141.333, 3), new NoteData(142, 0), new NoteData(142.333, 3), new NoteData(142.667, 0),
                new NoteData(143.333, 3), new NoteData(143.667, 1), new NoteData(144, 3), new NoteData(144.667, 1),
                new NoteData(145, 2), new NoteData(145.333, 0), new NoteData(146, 2), new NoteData(146.333, 0),
                new NoteData(146.667, 2), new NoteData(147.333, 0), new NoteData(147.667, 3), new NoteData(148, 0),
                new NoteData(148.667, 3), new NoteData(149, 0), new NoteData(149.333, 3), new NoteData(150, 1),
                new NoteData(150.333, 3), new NoteData(150.667, 0), new NoteData(151.333, 3), new NoteData(151.667, 0),
                new NoteData(152, 2), new NoteData(152.667, 1), new NoteData(153, 3), new NoteData(153.333, 1),
                new NoteData(154, 3), new NoteData(154.333, 0), new NoteData(154.667, 3), new NoteData(155.333, 0),
                new NoteData(155.667, 3), new NoteData(156, 1), new NoteData(156.667, 3), new NoteData(157, 0),
                new NoteData(157.333, 3), new NoteData(158, 0), new NoteData(158.333, 3), new NoteData(158.667, 1),
                new NoteData(159.333, 3), new NoteData(159.667, 0), new NoteData(160, 3), new NoteData(160.667, 0),
                new NoteData(161, 3), new NoteData(161.333, 0), new NoteData(162, 2), new NoteData(162.333, 0),
                new NoteData(162.667, 3), new NoteData(163.333, 0), new NoteData(163.667, 3), new NoteData(164, 1),
                new NoteData(164.667, 3), new NoteData(165, 0), new NoteData(165.333, 3), new NoteData(166, 1),
                new NoteData(166.333, 3), new NoteData(166.667, 1), new NoteData(167.333, 3), new NoteData(167.667, 0),
                new NoteData(168, 2), new NoteData(168.667, 0), new NoteData(169.333, 3), new NoteData(170.667, 0),
                new NoteData(171.333, 3), new NoteData(172, 0), new NoteData(172.667, 3), new NoteData(173.333, 1),
                new NoteData(173.667, 2), new NoteData(174, 1), new NoteData(174.333, 3), new NoteData(174.667, 0),
                new NoteData(175, 2), new NoteData(175.333, 0), new NoteData(175.667, 0), new NoteData(175.667, 3),
                new NoteData(176, 0), new NoteData(176, 3), new NoteData(176.333, 2), new NoteData(176.667, 0),
                new NoteData(177, 3), new NoteData(177.333, 0), new NoteData(177.667, 3), new NoteData(178, 0),
                new NoteData(178.333, 3), new NoteData(178.667, 0), new NoteData(179, 3), new NoteData(179.333, 0),
                new NoteData(179.667, 3), new NoteData(180, 0), new NoteData(180.333, 3), new NoteData(180.667, 0),
                new NoteData(181, 3), new NoteData(181.333, 0), new NoteData(181.333, 3), new NoteData(181.667, 3),
                new NoteData(182, 0), new NoteData(182.333, 3), new NoteData(182.667, 0), new NoteData(183, 3),
                new NoteData(183.333, 0), new NoteData(183.667, 3), new NoteData(184, 0), new NoteData(184.333, 3),
                new NoteData(184.667, 0), new NoteData(185, 3), new NoteData(185.333, 0), new NoteData(185.667, 3),
                new NoteData(186, 0), new NoteData(186.333, 3), new NoteData(186.667, 0), new NoteData(187, 3),
                new NoteData(187.333, 0), new NoteData(187.667, 3), new NoteData(188, 0), new NoteData(188.333, 3),
                new NoteData(188.667, 0), new NoteData(189, 3), new NoteData(189.333, 0), new NoteData(189.667, 3),
                new NoteData(190, 0), new NoteData(190.333, 3), new NoteData(190.667, 0), new NoteData(191, 3),
                new NoteData(191.333, 0), new NoteData(191.667, 3), new NoteData(192, 0), new NoteData(192, 3),
                new NoteData(192.333, 3), new NoteData(192.667, 0), new NoteData(193, 3), new NoteData(193.333, 0),
                new NoteData(193.667, 3), new NoteData(194, 0), new NoteData(194.333, 3), new NoteData(194.667, 0),
                new NoteData(195, 3), new NoteData(195.333, 0), new NoteData(196, 3), new NoteData(196.667, 0),
                new NoteData(197.333, 0), new NoteData(197.333, 3), new NoteData(198, 0), new NoteData(198.333, 2),
                new NoteData(198.667, 0), new NoteData(199, 3), new NoteData(199.333, 0), new NoteData(199.667, 2),
                new NoteData(200, 0), new NoteData(200.333, 3), new NoteData(200.667, 0), new NoteData(201, 3),
                new NoteData(201.333, 0), new NoteData(201.667, 2), new NoteData(202, 0), new NoteData(202.333, 3),
                new NoteData(202.667, 0), new NoteData(202.667, 3), new NoteData(203, 2), new NoteData(203.333, 0),
                new NoteData(203.667, 3), new NoteData(204, 0), new NoteData(204.333, 3), new NoteData(204.667, 0),
                new NoteData(205, 2), new NoteData(205.333, 0), new NoteData(205.667, 3), new NoteData(206, 0),
                new NoteData(206.333, 3), new NoteData(206.667, 0), new NoteData(207, 3), new NoteData(207.333, 0),
                new NoteData(207.667, 2), new NoteData(208, 1), new NoteData(208.333, 3), new NoteData(208.667, 0),
                new NoteData(209, 2), new NoteData(209.333, 1), new NoteData(209.667, 3), new NoteData(210, 0),
                new NoteData(210.333, 3), new NoteData(210.667, 1), new NoteData(211, 2), new NoteData(211.333, 0),
                new NoteData(211.667, 3), new NoteData(212, 0), new NoteData(212.333, 3), new NoteData(212.667, 0),
                new NoteData(213, 2), new NoteData(213.333, 0), new NoteData(213.333, 3), new NoteData(213.667, 2),
                new NoteData(214, 0), new NoteData(214.333, 3), new NoteData(214.667, 0), new NoteData(215, 2),
                new NoteData(215.333, 0), new NoteData(215.667, 3), new NoteData(216, 0), new NoteData(216.333, 2),
                new NoteData(216.667, 0), new NoteData(217, 3), new NoteData(217.333, 0), new NoteData(218, 3),
                new NoteData(218.333, 0), new NoteData(218.667, 2), new NoteData(219.333, 0), new NoteData(219.667, 3),
                new NoteData(220, 0), new NoteData(220.333, 2), new NoteData(220.667, 0), new NoteData(221, 3),
                new NoteData(221.333, 0), new NoteData(221.667, 3), new NoteData(222, 0), new NoteData(222.333, 2),
                new NoteData(222.667, 0), new NoteData(223, 3), new NoteData(223.333, 0), new NoteData(223.667, 2),
                new NoteData(224, 0), new NoteData(224, 3), new NoteData(224.333, 3), new NoteData(224.667, 0),
                new NoteData(225, 2), new NoteData(225.333, 0), new NoteData(225.667, 3), new NoteData(226, 0),
                new NoteData(226.333, 2), new NoteData(226.667, 1), new NoteData(227, 3), new NoteData(227.333, 0),
                new NoteData(227.667, 3), new NoteData(228, 0), new NoteData(228.333, 3), new NoteData(228.667, 0),
                new NoteData(229, 3), new NoteData(229.333, 0), new NoteData(229.667, 2), new NoteData(230, 0),
                new NoteData(230.333, 3), new NoteData(230.667, 0), new NoteData(231, 2), new NoteData(231.333, 0),
                new NoteData(231.667, 3), new NoteData(232, 1), new NoteData(232.333, 3), new NoteData(232.667, 0),
                new NoteData(233, 3), new NoteData(233.333, 0), new NoteData(233.667, 2), new NoteData(234, 0),
                new NoteData(234.333, 3), new NoteData(234.667, 0), new NoteData(234.667, 3), new NoteData(235, 2),
                new NoteData(235.333, 0), new NoteData(235.667, 3), new NoteData(236, 0), new NoteData(236.333, 2),
                new NoteData(236.667, 0), new NoteData(237, 3), new NoteData(237.333, 1), new NoteData(237.667, 2),
                new NoteData(238, 0), new NoteData(238.333, 3), new NoteData(238.667, 0), new NoteData(239, 3),
                new NoteData(239.333, 0), new NoteData(239.667, 3), new NoteData(240, 1), new NoteData(240.667, 2),
                new NoteData(241.333, 1), new NoteData(242, 2), new NoteData(242.667, 0), new NoteData(243.333, 3),
                new NoteData(244, 1), new NoteData(244.667, 2), new NoteData(245.333, 1), new NoteData(246, 3),
                new NoteData(246.667, 0), new NoteData(247.333, 2), new NoteData(248, 1), new NoteData(248.667, 3),
                new NoteData(249.333, 0), new NoteData(250, 2), new NoteData(250.667, 1), new NoteData(251.333, 3),
                new NoteData(252, 1), new NoteData(252.667, 2), new NoteData(253.333, 0), new NoteData(254, 2),
                new NoteData(254.667, 1), new NoteData(255.333, 3), new NoteData(256, 0), new NoteData(256.667, 2),
                new NoteData(257.333, 1), new NoteData(258, 3), new NoteData(258.667, 0), new NoteData(258.667, 2),
                new NoteData(259.333, 3), new NoteData(260, 1)
            };
            return OptimizeForVRDrumming(notes, minSameLaneGapSec: 0.60);
        }

        public static List<NoteData> BuildNormalNotes()
        {
            var notes = new List<NoteData>(829)
            {
                new NoteData(3.667, 2), new NoteData(4, 1), new NoteData(4.333, 3), new NoteData(4.667, 0),
                new NoteData(5, 2), new NoteData(5.333, 1), new NoteData(5.667, 3), new NoteData(6, 1),
                new NoteData(6.333, 2), new NoteData(6.667, 1), new NoteData(7, 3), new NoteData(7.333, 1),
                new NoteData(7.667, 2), new NoteData(8, 0), new NoteData(8.333, 3), new NoteData(8.667, 1),
                new NoteData(9, 2), new NoteData(9.333, 0), new NoteData(9.667, 3), new NoteData(10, 1),
                new NoteData(10.333, 2), new NoteData(10.667, 0), new NoteData(11, 3), new NoteData(11.333, 1),
                new NoteData(11.667, 2), new NoteData(12, 1), new NoteData(12.333, 3), new NoteData(12.667, 1),
                new NoteData(13, 2), new NoteData(13.333, 1), new NoteData(13.667, 3), new NoteData(14, 1),
                new NoteData(14.333, 2), new NoteData(14.667, 0), new NoteData(15, 3), new NoteData(15.333, 1),
                new NoteData(15.667, 2), new NoteData(16, 1), new NoteData(16.333, 3), new NoteData(16.667, 0),
                new NoteData(17, 2), new NoteData(17.333, 1), new NoteData(17.667, 3), new NoteData(18, 0),
                new NoteData(18.333, 2), new NoteData(18.667, 0), new NoteData(19, 3), new NoteData(19.333, 1),
                new NoteData(19.667, 2), new NoteData(20, 0), new NoteData(20.333, 3), new NoteData(20.667, 1),
                new NoteData(21, 2), new NoteData(21.333, 0), new NoteData(21.667, 3), new NoteData(22, 1),
                new NoteData(22.333, 2), new NoteData(22.667, 0), new NoteData(23, 3), new NoteData(23.333, 1),
                new NoteData(23.667, 2), new NoteData(24, 1), new NoteData(24.333, 3), new NoteData(24.667, 0),
                new NoteData(25, 2), new NoteData(25.333, 1), new NoteData(25.667, 2), new NoteData(26, 1),
                new NoteData(26.333, 2), new NoteData(26.667, 1), new NoteData(27, 2), new NoteData(27.333, 0),
                new NoteData(27.667, 2), new NoteData(28, 1), new NoteData(28.333, 2), new NoteData(28.667, 1),
                new NoteData(29, 2), new NoteData(29.333, 0), new NoteData(29.667, 2), new NoteData(30, 1),
                new NoteData(30.333, 2), new NoteData(30.667, 0), new NoteData(31, 2), new NoteData(31.333, 1),
                new NoteData(31.667, 3), new NoteData(32, 1), new NoteData(32.333, 2), new NoteData(32.667, 1),
                new NoteData(33, 2), new NoteData(33.333, 0), new NoteData(33.667, 2), new NoteData(34, 1),
                new NoteData(34.333, 2), new NoteData(34.667, 0), new NoteData(35, 2), new NoteData(35.333, 1),
                new NoteData(35.667, 2), new NoteData(36, 1), new NoteData(36.333, 2), new NoteData(36.667, 1),
                new NoteData(37, 2), new NoteData(37.333, 1), new NoteData(37.667, 2), new NoteData(38, 1),
                new NoteData(38.333, 2), new NoteData(38.667, 1), new NoteData(39, 3), new NoteData(39.333, 1),
                new NoteData(39.667, 2), new NoteData(40, 0), new NoteData(40.333, 3), new NoteData(40.667, 1),
                new NoteData(41, 2), new NoteData(41.333, 0), new NoteData(41.667, 3), new NoteData(42, 1),
                new NoteData(42.333, 2), new NoteData(42.667, 0), new NoteData(42.667, 3), new NoteData(43, 3),
                new NoteData(43.333, 0), new NoteData(43.667, 3), new NoteData(44, 1), new NoteData(44.333, 3),
                new NoteData(44.667, 0), new NoteData(45, 3), new NoteData(45.333, 0), new NoteData(45.667, 3),
                new NoteData(46, 0), new NoteData(46.333, 3), new NoteData(46.667, 0), new NoteData(47, 2),
                new NoteData(47.333, 1), new NoteData(47.667, 3), new NoteData(48, 0), new NoteData(48.333, 3),
                new NoteData(48.667, 1), new NoteData(49, 3), new NoteData(49.333, 1), new NoteData(49.667, 3),
                new NoteData(50, 0), new NoteData(50.333, 3), new NoteData(50.667, 0), new NoteData(51, 3),
                new NoteData(51.333, 0), new NoteData(51.667, 3), new NoteData(52, 0), new NoteData(52.333, 3),
                new NoteData(52.667, 1), new NoteData(53, 3), new NoteData(53.333, 0), new NoteData(53.333, 3),
                new NoteData(53.667, 3), new NoteData(54, 0), new NoteData(54.333, 3), new NoteData(54.667, 1),
                new NoteData(55, 3), new NoteData(55.333, 1), new NoteData(55.667, 3), new NoteData(56, 1),
                new NoteData(56.333, 2), new NoteData(56.667, 0), new NoteData(57, 3), new NoteData(57.333, 0),
                new NoteData(57.667, 3), new NoteData(58, 1), new NoteData(58.333, 3), new NoteData(58.667, 1),
                new NoteData(59, 3), new NoteData(59.333, 0), new NoteData(59.667, 3), new NoteData(60, 0),
                new NoteData(60.333, 3), new NoteData(60.667, 0), new NoteData(61, 3), new NoteData(61.333, 0),
                new NoteData(61.667, 3), new NoteData(62, 0), new NoteData(62.333, 3), new NoteData(62.667, 0),
                new NoteData(63, 3), new NoteData(63.333, 0), new NoteData(63.667, 3), new NoteData(64, 0),
                new NoteData(64, 3), new NoteData(64.333, 3), new NoteData(64.667, 0), new NoteData(65, 3),
                new NoteData(65.333, 0), new NoteData(65.667, 3), new NoteData(66, 0), new NoteData(66.333, 3),
                new NoteData(66.667, 1), new NoteData(67, 3), new NoteData(67.333, 0), new NoteData(67.667, 3),
                new NoteData(68, 0), new NoteData(68.333, 3), new NoteData(68.667, 0), new NoteData(69, 3),
                new NoteData(69.333, 1), new NoteData(69.667, 3), new NoteData(70, 0), new NoteData(70.333, 3),
                new NoteData(70.667, 0), new NoteData(71, 3), new NoteData(71.333, 0), new NoteData(71.667, 3),
                new NoteData(72, 0), new NoteData(72.333, 3), new NoteData(72.667, 0), new NoteData(73, 3),
                new NoteData(73.333, 0), new NoteData(73.667, 3), new NoteData(74, 0), new NoteData(74.333, 3),
                new NoteData(74.667, 0), new NoteData(75, 3), new NoteData(75.333, 0), new NoteData(75.667, 3),
                new NoteData(76, 0), new NoteData(76.333, 3), new NoteData(76.667, 0), new NoteData(77, 3),
                new NoteData(77.333, 1), new NoteData(77.667, 2), new NoteData(78, 1), new NoteData(78.333, 3),
                new NoteData(78.667, 0), new NoteData(78.833, 2), new NoteData(79, 1), new NoteData(79.167, 3),
                new NoteData(79.333, 0), new NoteData(79.5, 3), new NoteData(79.667, 0), new NoteData(80, 0),
                new NoteData(80, 3), new NoteData(80.333, 0), new NoteData(80.667, 3), new NoteData(81, 0),
                new NoteData(81.333, 3), new NoteData(81.667, 0), new NoteData(82, 3), new NoteData(82.333, 0),
                new NoteData(82.667, 3), new NoteData(83, 0), new NoteData(83.333, 3), new NoteData(83.667, 0),
                new NoteData(84, 3), new NoteData(84.333, 0), new NoteData(84.667, 3), new NoteData(85, 0),
                new NoteData(85.333, 0), new NoteData(85.333, 3), new NoteData(85.667, 0), new NoteData(86, 3),
                new NoteData(86.333, 0), new NoteData(86.667, 2), new NoteData(87, 0), new NoteData(87.333, 3),
                new NoteData(87.667, 0), new NoteData(88, 3), new NoteData(88.333, 0), new NoteData(88.667, 3),
                new NoteData(89, 0), new NoteData(89.333, 3), new NoteData(89.667, 0), new NoteData(90, 3),
                new NoteData(90.333, 0), new NoteData(90.667, 1), new NoteData(90.667, 2), new NoteData(91, 0),
                new NoteData(91.333, 3), new NoteData(91.667, 0), new NoteData(92, 3), new NoteData(92.333, 0),
                new NoteData(92.667, 3), new NoteData(93, 0), new NoteData(93.333, 3), new NoteData(93.667, 0),
                new NoteData(94, 3), new NoteData(94.333, 0), new NoteData(94.667, 3), new NoteData(95, 0),
                new NoteData(95.333, 3), new NoteData(95.667, 0), new NoteData(96, 1), new NoteData(96, 2),
                new NoteData(96.333, 0), new NoteData(96.667, 3), new NoteData(97, 0), new NoteData(97.333, 3),
                new NoteData(97.667, 0), new NoteData(98, 3), new NoteData(98.333, 0), new NoteData(98.667, 3),
                new NoteData(99, 0), new NoteData(99.333, 3), new NoteData(100, 1), new NoteData(100.667, 3),
                new NoteData(101, 0), new NoteData(101.333, 0), new NoteData(101.333, 3), new NoteData(101.667, 1),
                new NoteData(102, 3), new NoteData(102.333, 0), new NoteData(102.667, 2), new NoteData(103, 1),
                new NoteData(103.333, 3), new NoteData(103.667, 0), new NoteData(104, 3), new NoteData(104.333, 1),
                new NoteData(104.667, 3), new NoteData(105, 0), new NoteData(105.333, 3), new NoteData(105.667, 1),
                new NoteData(106, 3), new NoteData(106.333, 0), new NoteData(106.667, 1), new NoteData(106.667, 2),
                new NoteData(107, 0), new NoteData(107.333, 3), new NoteData(107.667, 0), new NoteData(108, 2),
                new NoteData(108.333, 0), new NoteData(108.667, 3), new NoteData(109, 0), new NoteData(109.333, 3),
                new NoteData(109.667, 1), new NoteData(110, 3), new NoteData(110.333, 0), new NoteData(110.667, 3),
                new NoteData(111, 1), new NoteData(111.333, 3), new NoteData(111.667, 0), new NoteData(112, 1),
                new NoteData(112, 2), new NoteData(112.333, 0), new NoteData(112.667, 3), new NoteData(113, 1),
                new NoteData(113.333, 3), new NoteData(113.667, 0), new NoteData(114, 3), new NoteData(114.333, 1),
                new NoteData(114.667, 3), new NoteData(115, 0), new NoteData(115.333, 3), new NoteData(115.667, 1),
                new NoteData(116, 3), new NoteData(116.333, 0), new NoteData(116.667, 3), new NoteData(117, 0),
                new NoteData(117.333, 1), new NoteData(117.333, 2), new NoteData(117.667, 0), new NoteData(118, 3),
                new NoteData(118.333, 1), new NoteData(118.667, 2), new NoteData(119, 0), new NoteData(119.333, 3),
                new NoteData(119.667, 0), new NoteData(120, 3), new NoteData(120.333, 0), new NoteData(120.667, 3),
                new NoteData(121, 0), new NoteData(121.333, 3), new NoteData(121.667, 1), new NoteData(122, 3),
                new NoteData(122.333, 0), new NoteData(122.667, 2), new NoteData(123, 1), new NoteData(123.333, 2),
                new NoteData(123.667, 1), new NoteData(124, 3), new NoteData(124.333, 1), new NoteData(124.667, 2),
                new NoteData(125, 1), new NoteData(125.333, 3), new NoteData(125.667, 0), new NoteData(126, 2),
                new NoteData(126.333, 1), new NoteData(126.667, 2), new NoteData(127, 1), new NoteData(127.333, 2),
                new NoteData(127.667, 1), new NoteData(128, 2), new NoteData(128.333, 1), new NoteData(128.667, 2),
                new NoteData(129, 1), new NoteData(129.333, 3), new NoteData(129.667, 1), new NoteData(130, 2),
                new NoteData(130.333, 1), new NoteData(130.667, 2), new NoteData(131, 1), new NoteData(131.333, 2),
                new NoteData(131.667, 1), new NoteData(132, 2), new NoteData(132.333, 1), new NoteData(132.667, 2),
                new NoteData(133, 1), new NoteData(133.333, 2), new NoteData(133.667, 1), new NoteData(134, 2),
                new NoteData(134.333, 1), new NoteData(134.667, 2), new NoteData(135, 1), new NoteData(135.333, 2),
                new NoteData(135.667, 1), new NoteData(136, 3), new NoteData(136.333, 0), new NoteData(136.667, 2),
                new NoteData(137, 1), new NoteData(137.333, 3), new NoteData(137.667, 0), new NoteData(138, 2),
                new NoteData(138.333, 1), new NoteData(138.667, 0), new NoteData(138.667, 3), new NoteData(139, 0),
                new NoteData(139.333, 3), new NoteData(139.667, 0), new NoteData(140, 3), new NoteData(140.333, 0),
                new NoteData(140.667, 3), new NoteData(141, 0), new NoteData(141.333, 3), new NoteData(141.667, 1),
                new NoteData(142, 3), new NoteData(142.333, 0), new NoteData(142.667, 3), new NoteData(143, 0),
                new NoteData(143.333, 3), new NoteData(143.667, 1), new NoteData(144, 3), new NoteData(144.333, 1),
                new NoteData(144.667, 2), new NoteData(145, 1), new NoteData(145.333, 3), new NoteData(145.667, 1),
                new NoteData(146, 2), new NoteData(146.333, 0), new NoteData(146.667, 2), new NoteData(147, 0),
                new NoteData(147.333, 3), new NoteData(147.667, 0), new NoteData(148, 3), new NoteData(148.333, 0),
                new NoteData(148.667, 3), new NoteData(149, 0), new NoteData(149.333, 0), new NoteData(149.333, 3),
                new NoteData(149.667, 0), new NoteData(150, 2), new NoteData(150.333, 0), new NoteData(150.667, 3),
                new NoteData(151, 0), new NoteData(151.333, 3), new NoteData(151.667, 0), new NoteData(152, 2),
                new NoteData(152.333, 0), new NoteData(152.667, 2), new NoteData(153, 1), new NoteData(153.333, 2),
                new NoteData(153.667, 0), new NoteData(154, 3), new NoteData(154.333, 0), new NoteData(154.667, 3),
                new NoteData(155, 1), new NoteData(155.333, 3), new NoteData(155.667, 0), new NoteData(156, 2),
                new NoteData(156.333, 0), new NoteData(156.667, 3), new NoteData(157, 0), new NoteData(157.333, 3),
                new NoteData(157.667, 0), new NoteData(158, 3), new NoteData(158.333, 0), new NoteData(158.667, 2),
                new NoteData(159, 0), new NoteData(159.333, 3), new NoteData(159.667, 0), new NoteData(160, 0),
                new NoteData(160, 3), new NoteData(160.333, 0), new NoteData(160.667, 3), new NoteData(161, 0),
                new NoteData(161.333, 3), new NoteData(161.667, 0), new NoteData(162, 2), new NoteData(162.333, 0),
                new NoteData(162.667, 3), new NoteData(163, 0), new NoteData(163.333, 3), new NoteData(163.667, 0),
                new NoteData(164, 2), new NoteData(164.333, 0), new NoteData(164.667, 3), new NoteData(165, 0),
                new NoteData(165.333, 3), new NoteData(165.667, 0), new NoteData(166, 2), new NoteData(166.333, 0),
                new NoteData(166.667, 2), new NoteData(167, 0), new NoteData(167.333, 3), new NoteData(167.667, 0),
                new NoteData(168, 2), new NoteData(168.333, 0), new NoteData(168.667, 3), new NoteData(169, 0),
                new NoteData(169.333, 2), new NoteData(169.667, 0), new NoteData(170, 3), new NoteData(170.333, 0),
                new NoteData(170.667, 3), new NoteData(171, 0), new NoteData(171.333, 3), new NoteData(171.667, 0),
                new NoteData(172, 3), new NoteData(172.333, 0), new NoteData(172.667, 3), new NoteData(173, 0),
                new NoteData(173.333, 2), new NoteData(173.667, 1), new NoteData(174, 2), new NoteData(174.333, 0),
                new NoteData(174.667, 3), new NoteData(174.833, 1), new NoteData(175, 2), new NoteData(175.167, 0),
                new NoteData(175.333, 3), new NoteData(175.5, 0), new NoteData(175.667, 3), new NoteData(176, 0),
                new NoteData(176, 3), new NoteData(176.333, 2), new NoteData(176.667, 0), new NoteData(177, 3),
                new NoteData(177.333, 0), new NoteData(177.667, 3), new NoteData(178, 0), new NoteData(178.333, 3),
                new NoteData(178.667, 0), new NoteData(179, 3), new NoteData(179.333, 0), new NoteData(179.667, 3),
                new NoteData(180, 0), new NoteData(180.333, 3), new NoteData(180.667, 0), new NoteData(181, 3),
                new NoteData(181.333, 0), new NoteData(181.333, 3), new NoteData(181.667, 3), new NoteData(182, 0),
                new NoteData(182.333, 3), new NoteData(182.667, 0), new NoteData(183, 3), new NoteData(183.333, 0),
                new NoteData(183.667, 3), new NoteData(184, 0), new NoteData(184.333, 3), new NoteData(184.667, 0),
                new NoteData(185, 3), new NoteData(185.333, 0), new NoteData(185.667, 3), new NoteData(186, 0),
                new NoteData(186.333, 3), new NoteData(186.667, 0), new NoteData(186.667, 3), new NoteData(187, 3),
                new NoteData(187.333, 0), new NoteData(187.667, 3), new NoteData(188, 0), new NoteData(188.333, 3),
                new NoteData(188.667, 0), new NoteData(189, 3), new NoteData(189.333, 0), new NoteData(189.667, 3),
                new NoteData(190, 0), new NoteData(190.333, 3), new NoteData(190.667, 0), new NoteData(191, 3),
                new NoteData(191.333, 0), new NoteData(191.667, 3), new NoteData(192, 0), new NoteData(192, 3),
                new NoteData(192.333, 3), new NoteData(192.667, 0), new NoteData(193, 3), new NoteData(193.333, 0),
                new NoteData(193.667, 3), new NoteData(194, 0), new NoteData(194.333, 3), new NoteData(194.667, 0),
                new NoteData(195, 3), new NoteData(195.333, 0), new NoteData(196, 3), new NoteData(196.667, 0),
                new NoteData(197.333, 0), new NoteData(197.333, 3), new NoteData(197.667, 0), new NoteData(198, 0),
                new NoteData(198, 3), new NoteData(198.333, 1), new NoteData(198.667, 3), new NoteData(199, 0),
                new NoteData(199.333, 3), new NoteData(199.667, 1), new NoteData(199.833, 2), new NoteData(200, 0),
                new NoteData(200.333, 3), new NoteData(200.667, 0), new NoteData(201, 3), new NoteData(201.167, 1),
                new NoteData(201.333, 3), new NoteData(201.667, 0), new NoteData(202, 3), new NoteData(202.333, 1),
                new NoteData(202.667, 0), new NoteData(202.667, 3), new NoteData(203, 1), new NoteData(203.333, 0),
                new NoteData(203.333, 3), new NoteData(203.667, 1), new NoteData(203.833, 2), new NoteData(204, 0),
                new NoteData(204.333, 3), new NoteData(204.667, 0), new NoteData(205, 2), new NoteData(205.167, 1),
                new NoteData(205.333, 3), new NoteData(205.667, 0), new NoteData(206, 3), new NoteData(206.333, 0),
                new NoteData(206.667, 3), new NoteData(207, 0), new NoteData(207.333, 0), new NoteData(207.333, 3),
                new NoteData(207.667, 1), new NoteData(208, 1), new NoteData(208, 2), new NoteData(208.333, 0),
                new NoteData(208.667, 3), new NoteData(209, 1), new NoteData(209.167, 2), new NoteData(209.333, 1),
                new NoteData(209.667, 3), new NoteData(210, 0), new NoteData(210.333, 3), new NoteData(210.667, 1),
                new NoteData(211, 2), new NoteData(211.333, 0), new NoteData(211.333, 3), new NoteData(211.667, 2),
                new NoteData(212, 0), new NoteData(212.333, 3), new NoteData(212.667, 0), new NoteData(212.667, 3),
                new NoteData(213, 2), new NoteData(213.333, 0), new NoteData(213.333, 3), new NoteData(213.667, 2),
                new NoteData(214, 0), new NoteData(214.333, 3), new NoteData(214.5, 1), new NoteData(214.667, 3),
                new NoteData(215, 0), new NoteData(215.333, 0), new NoteData(215.333, 3), new NoteData(215.667, 1),
                new NoteData(215.833, 2), new NoteData(216, 0), new NoteData(216.333, 3), new NoteData(216.667, 0),
                new NoteData(217, 3), new NoteData(217.167, 1), new NoteData(217.333, 3), new NoteData(217.667, 0),
                new NoteData(218, 0), new NoteData(218, 3), new NoteData(218.333, 0), new NoteData(218.667, 1),
                new NoteData(218.667, 2), new NoteData(219, 0), new NoteData(219.333, 0), new NoteData(219.333, 3),
                new NoteData(219.667, 1), new NoteData(219.833, 3), new NoteData(220, 0), new NoteData(220.333, 2),
                new NoteData(220.667, 0), new NoteData(220.667, 3), new NoteData(221, 2), new NoteData(221.167, 1),
                new NoteData(221.333, 3), new NoteData(221.667, 0), new NoteData(222, 0), new NoteData(222, 3),
                new NoteData(222.333, 1), new NoteData(222.667, 3), new NoteData(223, 0), new NoteData(223.333, 0),
                new NoteData(223.333, 3), new NoteData(223.667, 1), new NoteData(224, 0), new NoteData(224, 3),
                new NoteData(224.333, 0), new NoteData(224.667, 0), new NoteData(224.667, 3), new NoteData(225, 1),
                new NoteData(225.167, 2), new NoteData(225.333, 0), new NoteData(225.667, 3), new NoteData(226, 0),
                new NoteData(226.333, 2), new NoteData(226.5, 1), new NoteData(226.667, 2), new NoteData(227, 0),
                new NoteData(227.333, 0), new NoteData(227.333, 3), new NoteData(227.667, 0), new NoteData(228, 3),
                new NoteData(228.333, 0), new NoteData(228.667, 3), new NoteData(229, 0), new NoteData(229.167, 2),
                new NoteData(229.333, 0), new NoteData(229.333, 3), new NoteData(229.667, 2), new NoteData(230, 0),
                new NoteData(230, 3), new NoteData(230.333, 2), new NoteData(230.667, 0), new NoteData(231, 3),
                new NoteData(231.333, 0), new NoteData(231.333, 3), new NoteData(231.667, 3), new NoteData(232, 1),
                new NoteData(232.333, 3), new NoteData(232.667, 0), new NoteData(233, 3), new NoteData(233.333, 0),
                new NoteData(233.667, 2), new NoteData(234, 0), new NoteData(234.333, 3), new NoteData(234.667, 0),
                new NoteData(234.667, 3), new NoteData(235, 2), new NoteData(235.333, 0), new NoteData(235.333, 3),
                new NoteData(235.667, 2), new NoteData(235.833, 1), new NoteData(236, 3), new NoteData(236.333, 0),
                new NoteData(236.667, 3), new NoteData(237, 1), new NoteData(237.167, 2), new NoteData(237.333, 1),
                new NoteData(237.667, 3), new NoteData(238, 0), new NoteData(238, 3), new NoteData(238.333, 2),
                new NoteData(238.667, 0), new NoteData(239, 3), new NoteData(239.333, 0), new NoteData(239.667, 3),
                new NoteData(240, 1), new NoteData(240.667, 2), new NoteData(241, 0), new NoteData(241.333, 2),
                new NoteData(241.667, 1), new NoteData(242, 2), new NoteData(242.333, 1), new NoteData(242.667, 3),
                new NoteData(243, 1), new NoteData(243.333, 2), new NoteData(243.667, 1), new NoteData(244, 2),
                new NoteData(244.333, 0), new NoteData(244.667, 2), new NoteData(245, 1), new NoteData(245.333, 2),
                new NoteData(245.667, 0), new NoteData(246, 3), new NoteData(246.333, 1), new NoteData(246.667, 2),
                new NoteData(247, 1), new NoteData(247.333, 2), new NoteData(247.667, 1), new NoteData(248, 2),
                new NoteData(248.333, 0), new NoteData(248.667, 3), new NoteData(249, 1), new NoteData(249.333, 2),
                new NoteData(249.667, 0), new NoteData(250, 2), new NoteData(250.333, 1), new NoteData(250.667, 3),
                new NoteData(251, 0), new NoteData(251.333, 2), new NoteData(251.667, 1), new NoteData(252, 2),
                new NoteData(252.333, 1), new NoteData(252.667, 2), new NoteData(253, 1), new NoteData(253.333, 3),
                new NoteData(253.667, 0), new NoteData(254, 2), new NoteData(254.333, 1), new NoteData(254.667, 2),
                new NoteData(255, 1), new NoteData(255.333, 3), new NoteData(255.667, 0), new NoteData(256, 2),
                new NoteData(256.333, 1), new NoteData(256.667, 3), new NoteData(257, 0), new NoteData(257.333, 2),
                new NoteData(257.667, 1), new NoteData(258, 3), new NoteData(258.333, 0), new NoteData(258.667, 0),
                new NoteData(258.667, 3), new NoteData(259, 1), new NoteData(259.333, 2), new NoteData(259.667, 0),
                new NoteData(260, 3)
            };
            return OptimizeForVRDrumming(notes, minSameLaneGapSec: 0.56);
        }

        /// <summary>
        /// 리듬게임 숙련자를 위한 프로 하드 채보 (90.00 BPM 전 구간 모든 비트·8분음표 + 드롭 16분음표 스트림 & 양손 동시타).
        /// 인트로(4s) ~ 드롭1(80s) ~ 드롭2 클라이맥스(176s~240s) ~ 아웃트로(260s)까지 빈틈없이 리듬을 타격합니다.
        /// </summary>
        public static List<NoteData> BuildHardNotes()
        {
            const double beatSec = 60.0 / FadeBpm; // 0.6666667s
            var notes = new List<NoteData>(1400);

            void Add(double beat, int lane)
            {
                double t = System.Math.Round(beat * beatSec, 3);
                notes.Add(new NoteData(t, lane));
            }

            void AddChord(double beat, int leftLane, int rightLane)
            {
                Add(beat, leftLane);
                Add(beat, rightLane);
            }

            // 4레일 교차/계단 패턴 테이블 (왼손 0,1 / 오른손 2,3 자연스러운 번갈아치기)
            int[] stairUpDown = { 0, 1, 2, 3, 2, 1, 0, 2 };
            int[] crossFlow   = { 0, 2, 1, 3, 2, 0, 3, 1 };
            int[] dropStreamA = { 0, 3, 1, 2, 0, 2, 1, 3 };
            int[] dropStreamB = { 3, 0, 2, 1, 3, 1, 2, 0 };
            int[] rollFourA   = { 1, 2, 0, 3 };
            int[] rollFourB   = { 2, 1, 3, 0 };
            int[] cascadeR    = { 0, 1, 2, 3 };
            int[] cascadeL    = { 3, 2, 1, 0 };

            // 1. 인트로 플럭 (Beat 6 = 4.00s ~ Beat 32 = 21.33s): 매 8분음표(0.5박) 흐름 + 마디 첫박 동시타
            for (int step = 12; step < 64; step++) // step = 0.5 beat 단위
            {
                double b = step * 0.5;
                int local = step - 12;
                if (local % 8 == 0)
                {
                    AddChord(b, (local / 8) % 2 == 0 ? 0 : 1, (local / 8) % 2 == 0 ? 3 : 2);
                }
                else
                {
                    Add(b, stairUpDown[local % stairUpDown.Length]);
                }
            }

            // 2. 벌스 1 & 프리드롭 (Beat 32 = 21.33s ~ Beat 108 = 72.00s): 전 8분음표 + 싱코페이션 동시타 + 4마디 끝 16분 필인
            for (int step = 64; step < 216; step++)
            {
                double b = step * 0.5;
                int local = step - 64;
                int inBar = local % 8;        // 1마디 = 8스텝(8분음표 8개)
                int barIdx = local / 8;

                if (inBar == 0)
                {
                    // 마디 첫박 묵직한 양손 동시타
                    if (barIdx % 2 == 0) AddChord(b, 0, 3);
                    else AddChord(b, 1, 2);
                }
                else if (inBar == 4 && barIdx >= 6)
                {
                    // 후반부 3박 스네어 양손 동시타
                    if (barIdx % 2 == 0) AddChord(b, 1, 3);
                    else AddChord(b, 0, 2);
                }
                else
                {
                    int[] pat = (barIdx % 2 == 0) ? crossFlow : stairUpDown;
                    Add(b, pat[inBar]);
                }

                // 4마디 끝(4박)에 16분음표 턴어라운드(0.25박) 삽입
                if (barIdx % 4 == 3 && (inBar == 6 || inBar == 7))
                {
                    Add(b + 0.25, inBar == 6 ? 2 : 1);
                }
            }

            // 3. 드롭 1 빌드업 스네어 롤 (Beat 108 = 72.00s ~ Beat 120 = 80.00s)
            for (int step = 216; step < 228; step++) // 72s ~ 76s: 8분음표 추진
            {
                double b = step * 0.5;
                int k = step - 216;
                if (k % 2 == 0) AddChord(b, 0, 3);
                else Add(b, (k % 4 == 1) ? 1 : 2);
            }
            for (int q = 0; q < 23; q++) // 76s ~ 79.83s: 고속 16분음표(0.25박) 롤 & 계단!
            {
                double b = 114.0 + q * 0.25;
                if (q < 12)
                {
                    Add(b, rollFourA[q % 4]);
                }
                else if (q < 20)
                {
                    Add(b, rollFourB[q % 4]);
                }
                else
                {
                    Add(b, cascadeR[(q - 20) % 4]);
                }
            }

            // 4. DROP 1 (Beat 120 = 80.00s ~ Beat 184 = 122.67s): 전 비트+8분 스트림 + 16분 계단 필 + 양손 동시타!
            for (int step = 240; step < 368; step++)
            {
                double b = step * 0.5;
                int local = step - 240;
                int inBar = local % 8;
                int barIdx = local / 8;

                if (inBar == 0)
                {
                    if (barIdx % 2 == 0) AddChord(b, 0, 3);
                    else AddChord(b, 1, 2);
                }
                else if (inBar == 4)
                {
                    if (barIdx % 2 == 0) AddChord(b, 0, 2);
                    else AddChord(b, 1, 3);
                }
                else
                {
                    int[] pat = (barIdx % 2 == 0) ? dropStreamA : dropStreamB;
                    Add(b, pat[inBar]);
                }

                // 2마디마다 4박 구간 16분음표(0.25박) 쾌감 계단 런
                if (barIdx % 2 == 1 && (inBar == 6 || inBar == 7))
                {
                    int[] casc = (barIdx % 4 == 1) ? cascadeR : cascadeL;
                    Add(b + 0.25, casc[(inBar - 6) * 2 + 1]);
                }
            }

            // 5. 미드 브레이크다운 (Beat 184 = 122.67s ~ Beat 208 = 138.67s): 쉬지 않고 이어지는 유려한 8분 웨이브
            for (int step = 368; step < 416; step++)
            {
                double b = step * 0.5;
                int local = step - 368;
                if (local % 8 == 0) AddChord(b, 1, 2);
                else Add(b, stairUpDown[local % stairUpDown.Length]);
            }

            // 6. 벌스 2 & 드롭 2 초대형 빌드업 (Beat 208 = 138.67s ~ Beat 264 = 176.00s)
            for (int step = 416; step < 504; step++) // 138.67s ~ 168.00s
            {
                double b = step * 0.5;
                int local = step - 416;
                int inBar = local % 8;
                int barIdx = local / 8;

                if (inBar == 0) AddChord(b, barIdx % 2 == 0 ? 0 : 1, barIdx % 2 == 0 ? 3 : 2);
                else if (inBar == 4) AddChord(b, barIdx % 2 == 0 ? 1 : 0, barIdx % 2 == 0 ? 3 : 2);
                else Add(b, (barIdx % 2 == 0 ? crossFlow : dropStreamB)[inBar]);

                if (barIdx % 2 == 1 && inBar == 7)
                {
                    Add(b + 0.25, barIdx % 4 == 1 ? 1 : 2);
                }
            }
            for (int q = 0; q < 47; q++) // Beat 252 (168s) ~ Beat 263.75 (175.83s): 16분음표 클라이맥스 롤!
            {
                double b = 252.0 + q * 0.25;
                if (q < 16)
                {
                    if (q % 2 == 0) Add(b, crossFlow[(q / 2) % 8]);
                }
                else if (q < 32)
                {
                    Add(b, rollFourA[q % 4]);
                }
                else
                {
                    int[] casc = ((q / 4) % 2 == 0) ? cascadeR : cascadeL;
                    Add(b, casc[q % 4]);
                }
            }

            // 7. DROP 2 CLIMAX (Beat 264 = 176.00s ~ Beat 360 = 240.00s): 리듬게임 고수 전용 하이라이트 풀스트림!
            for (int step = 528; step < 720; step++)
            {
                double b = step * 0.5;
                int local = step - 528;
                int inBar = local % 8;
                int barIdx = local / 8;

                if (inBar == 0)
                {
                    AddChord(b, 0, 3);
                }
                else if (inBar == 4)
                {
                    AddChord(b, 1, 2);
                }
                else if (inBar == 2 && barIdx >= 8)
                {
                    AddChord(b, barIdx % 2 == 0 ? 0 : 1, barIdx % 2 == 0 ? 2 : 3);
                }
                else
                {
                    int[] pat = (barIdx % 2 == 0) ? dropStreamA : dropStreamB;
                    Add(b, pat[inBar]);
                }

                // 매 홀수 마디 후반 16분음표 스트림 + 마지막 4마디(bar 20~23) 폭주 16분음표 계단!
                bool intenseEnd = barIdx >= 20;
                if ((barIdx % 2 == 1 && (inBar == 5 || inBar == 6 || inBar == 7)) ||
                    (intenseEnd && (inBar == 1 || inBar == 3 || inBar == 5 || inBar == 7)))
                {
                    int[] casc = ((barIdx + inBar) % 2 == 0) ? cascadeR : cascadeL;
                    Add(b + 0.25, casc[inBar % 4]);
                }
            }

            // 8. 아웃트로 (Beat 360 = 240.00s ~ Beat 390 = 260.00s): 깔끔한 8분음표 마무리 + 피날레 동시타
            for (int step = 720; step < 780; step++)
            {
                double b = step * 0.5;
                int local = step - 720;
                if (local % 8 == 0) AddChord(b, 0, 3);
                else Add(b, stairUpDown[local % stairUpDown.Length]);
            }
            AddChord(390.0, 0, 3); // 260.00s 그랜드 피날레!

            return OptimizeForVRDrumming(notes, minSameLaneGapSec: 0.48);
        }

        /// <summary>
        /// VR 드럼 스틱 타격 최적화 패스:
        /// - 같은 레일을 빠르게 연달아 타격(Same-Lane Jack)하지 않도록 최소 휴식 간격(minSameLaneGapSec)을 보장합니다.
        /// - 단일 타격은 왼손(0,1)/오른손(2,3) 교차 흐름과 가장 오래 쉰 레일로 자연스럽게 분산 배치합니다.
        /// - 동시 타격은 양손(왼손 0~1 + 오른손 2~3) 대칭 조합((0,3) <-> (1,2) <-> (0,2) <-> (1,3))으로 전환해
        ///   빠른 구간에서도 무리한 동일 패드 연타 없이 시원한 양손 타격감을 유지합니다.
        /// </summary>
        public static List<NoteData> OptimizeForVRDrumming(List<NoteData> rawNotes, double minSameLaneGapSec)
        {
            if (rawNotes == null || rawNotes.Count == 0)
            {
                return new List<NoteData>();
            }

            var sorted = new List<NoteData>(rawNotes);
            sorted.Sort((a, b) =>
            {
                int cmp = a.targetTime.CompareTo(b.targetTime);
                return cmp != 0 ? cmp : a.laneIndex.CompareTo(b.laneIndex);
            });

            // 1) 동시 타격 그룹(0.025초 이내) 단위로 묶기
            var groups = new List<List<NoteData>>();
            for (int i = 0; i < sorted.Count; i++)
            {
                NoteData nd = sorted[i];
                nd.laneIndex = nd.laneIndex < 0 ? 0 : (nd.laneIndex > 3 ? 3 : nd.laneIndex);

                if (groups.Count > 0 && System.Math.Abs(nd.targetTime - groups[groups.Count - 1][0].targetTime) < 0.025)
                {
                    groups[groups.Count - 1].Add(nd);
                }
                else
                {
                    groups.Add(new List<NoteData> { nd });
                }
            }

            // 양손 자연스러운 동시 타격 페어 목록 (외곽, 중앙, 좌교차, 우교차)
            int[,] chordPairs =
            {
                { 0, 3 },
                { 1, 2 },
                { 0, 2 },
                { 1, 3 }
            };

            double[] lastLaneTime = { -10.0, -10.0, -10.0, -10.0 };
            int lastSingleLane = -1;
            var result = new List<NoteData>(sorted.Count);

            for (int g = 0; g < groups.Count; g++)
            {
                List<NoteData> grp = groups[g];
                double t = grp[0].targetTime;

                if (grp.Count == 1)
                {
                    int origLane = grp[0].laneIndex;
                    int chosenLane = origLane;

                    bool origSafe = (t - lastLaneTime[origLane]) >= minSameLaneGapSec;
                    if (!origSafe)
                    {
                        // 왼손(0,1) <-> 오른손(2,3) 번갈아치기를 우선하면서 가장 여유로운 레일 선택
                        bool preferRight = (lastSingleLane == 0 || lastSingleLane == 1);
                        double bestScore = double.NegativeInfinity;

                        for (int lane = 0; lane < 4; lane++)
                        {
                            double gap = t - lastLaneTime[lane];
                            if (gap < minSameLaneGapSec) continue;

                            bool isRight = lane >= 2;
                            double score = gap;
                            if (lastSingleLane >= 0 && isRight == preferRight) score += 0.35;
                            if (lane == lastSingleLane) score -= 0.60;

                            if (score > bestScore)
                            {
                                bestScore = score;
                                chosenLane = lane;
                            }
                        }

                        // 극고속 구간에서 모든 레일이 minSameLaneGapSec 미만이면 가장 오래 쉰 레일 선택 (최소 0.28s 보장)
                        if (bestScore == double.NegativeInfinity)
                        {
                            int freshest = 0;
                            double maxGap = t - lastLaneTime[0];
                            for (int lane = 1; lane < 4; lane++)
                            {
                                double gap = t - lastLaneTime[lane];
                                if (gap > maxGap)
                                {
                                    maxGap = gap;
                                    freshest = lane;
                                }
                            }
                            if (maxGap < 0.28)
                            {
                                continue;
                            }
                            chosenLane = freshest;
                        }
                    }

                    lastLaneTime[chosenLane] = t;
                    lastSingleLane = chosenLane;
                    result.Add(new NoteData(t, chosenLane));
                }
                else
                {
                    // 동시 타격: 최대 2노트(양손 1개씩)로 정규화하고, 두 레일 모두 빠른 연타가 없도록 배치
                    int origA = grp[0].laneIndex;
                    int origB = grp[1].laneIndex;
                    if (origA > origB) { int tmp = origA; origA = origB; origB = tmp; }

                    bool origBothSafe = origA != origB
                        && origA <= 1 && origB >= 2
                        && (t - lastLaneTime[origA]) >= minSameLaneGapSec
                        && (t - lastLaneTime[origB]) >= minSameLaneGapSec;

                    int chosenA = origA;
                    int chosenB = origB;

                    if (!origBothSafe)
                    {
                        double bestPairScore = double.NegativeInfinity;
                        bool foundSafePair = false;

                        for (int p = 0; p < 4; p++)
                        {
                            int a = chordPairs[p, 0];
                            int b = chordPairs[p, 1];
                            double gapA = t - lastLaneTime[a];
                            double gapB = t - lastLaneTime[b];
                            double minGap = gapA < gapB ? gapA : gapB;

                            if (minGap >= minSameLaneGapSec)
                            {
                                // 외곽(0,3)/중앙(1,2) 대칭 페어 약간 선호 + 가장 여유 있는 페어 선택
                                double symmetryBonus = ((a == 0 && b == 3) || (a == 1 && b == 2)) ? 0.15 : 0.0;
                                double score = minGap + (gapA + gapB) * 0.15 + symmetryBonus;
                                if (score > bestPairScore)
                                {
                                    bestPairScore = score;
                                    chosenA = a;
                                    chosenB = b;
                                    foundSafePair = true;
                                }
                            }
                        }

                        if (!foundSafePair)
                        {
                            // 두 레일 모두 여유가 안 되면, 가장 오래 쉰 레일 1개의 깔끔한 단일 타격으로 완화해 연타 피로 방지
                            int freshest = 0;
                            double maxGap = t - lastLaneTime[0];
                            for (int lane = 1; lane < 4; lane++)
                            {
                                double gap = t - lastLaneTime[lane];
                                if (gap > maxGap)
                                {
                                    maxGap = gap;
                                    freshest = lane;
                                }
                            }
                            if (maxGap >= minSameLaneGapSec * 0.85)
                            {
                                lastLaneTime[freshest] = t;
                                lastSingleLane = freshest;
                                result.Add(new NoteData(t, freshest));
                            }
                            continue;
                        }
                    }

                    lastLaneTime[chosenA] = t;
                    lastLaneTime[chosenB] = t;
                    lastSingleLane = -1;
                    result.Add(new NoteData(t, chosenA));
                    result.Add(new NoteData(t, chosenB));
                }
            }

            return result;
        }
    }
}
